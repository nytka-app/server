using Microsoft.Extensions.Options;
using Nytka.Audio.Vad;
using Nytka.Server;
using Nytka.Server.Ai;
using Nytka.Server.Api;
using Nytka.Server.Ask;
using Nytka.Server.Auth;
using Nytka.Server.Calendar;
using Nytka.Server.DayEvents;
using Nytka.Server.Digests;
using Nytka.Server.Events;
using Nytka.Server.Import;
using Nytka.Server.Insights;
using Nytka.Server.Nudges;
using Nytka.Server.Jobs;
using Nytka.Server.Labeling;
using Nytka.Server.Mcp;
using Nytka.Server.Memories;
using Nytka.Server.People;
using Nytka.Server.Pipeline;
using Nytka.Server.Privacy;
using Nytka.Server.Quality;
using Nytka.Server.Rethink;
using Nytka.Server.Search;
using Nytka.Server.Settings;
using Nytka.Server.Situations;
using Nytka.Server.Speech;
using Nytka.Server.Rollups;
using Nytka.Server.Related;
using Nytka.Server.Tags;
using Nytka.Server.Topics;
using Nytka.Server.Tracks;
using Nytka.Server.Transcription;
using Nytka.Server.Usage;
using Nytka.Server.Voice;
using Nytka.Server.WebRecorder;
using Nytka.Server.Webhooks;
using Nytka.Storage;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;
using Switchknife.Migrations;

var builder = WebApplication.CreateBuilder(args);

// The hosting log line for a request carries its path and query, which hold a tag name (invariant 5).
builder.Host.UseSerilog((context, logging) => logging
    .MinimumLevel.Override("Microsoft.AspNetCore.Hosting.Diagnostics", LogEventLevel.Warning)
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new RenderedCompactJsonFormatter()));

// The settings layer goes in before anything binds options: environment, then table, then defaults.
builder.AddNytkaSettingsLayer();

builder.Services.AddOptions<NytkaOptions>()
    .Bind(builder.Configuration.GetSection(NytkaOptions.Section))
    .Validate(o => o.AdminToken.Length >= 32, "Nytka__AdminToken must be at least 32 characters.")
    .Validate(o => Uri.TryCreate(o.Stt.Url, UriKind.Absolute, out var url) && url.Scheme is "http" or "https",
        "Nytka__Stt__Url must be an absolute http or https URL.")
    .Validate(o => o.Conversations.Gap > TimeSpan.Zero, "Nytka__Conversations__Gap must be positive.")
    .Validate(o => o.Audio.RetentionDays >= 0, "Nytka__Audio__RetentionDays cannot be negative.")
    .ValidateOnStart();

builder.Services.AddNytkaStorage();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<JobRunner>();
builder.Services.AddSingleton<Scheduler>();
builder.Services.AddSingleton<BatchRetryQueue>();
builder.Services.AddSingleton<PlaybackCache>();
builder.Services.AddHostedService<JobRunnerService>();
builder.Services.AddHostedService<SchedulerService>();
builder.Services.AddSingleton<NamedPeopleLookup>(sp => sp.GetRequiredService<PeopleStore>().NamesAsync);
builder.Services.AddHttpClient<TranscriptionClient>(client => client.Timeout = TranscriptionClient.Timeout);
// Each call has its own timeout (SonioxClient), and the default loggers would log every call's URL.
builder.Services.AddHttpClient<SonioxClient>(client => client.Timeout = Timeout.InfiniteTimeSpan)
    .RemoveAllLoggers();
builder.Services.AddHttpClient<VoiceprintClient>(client => client.Timeout = VoiceprintClient.Timeout)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// One model for the process; the Audio lane runs one job at a time, and Silero is not thread-safe.
builder.Services.AddSingleton<IVoiceActivityDetector>(_ => new SileroVad());
builder.Services.AddScoped<IJobHandler, ProcessSessionHandler>();
builder.Services.AddScoped<IJobHandler, TranscribeHandler>();
builder.Services.AddScoped<IJobHandler, TranscribeConversationHandler>();
builder.Services.AddScoped<IJobHandler, CloseConversationsHandler>();
builder.Services.AddScoped<IJobHandler, RetentionHandler>();

// Every feature hangs off one hook, in this order. A hook is filled in where it lives, never here.
builder.Services.AddNytkaEvents();
builder.Services.AddNytkaAuth();
builder.Services.AddNytkaSettings();
builder.Services.AddNytkaAi();
builder.Services.AddNytkaAsk();
builder.Services.AddNytkaMcp();
builder.Services.AddNytkaMemories();
builder.Services.AddNytkaSearch();
builder.Services.AddNytkaDigests();
builder.Services.AddNytkaWebhooks();
builder.Services.AddNytkaVoice();
builder.Services.AddNytkaPeople();
builder.Services.AddNytkaTags();
builder.Services.AddNytkaPrivacy();
builder.Services.AddNytkaTopics();
builder.Services.AddNytkaRollups();
builder.Services.AddNytkaDayEvents();
builder.Services.AddNytkaRelated();
builder.Services.AddNytkaCalendar();
builder.Services.AddNytkaSpeech();
builder.Services.AddNytkaUsage();
builder.Services.AddNytkaQuality();
builder.Services.AddNytkaInsights();
builder.Services.AddNytkaTracks();
builder.Services.AddNytkaSituations();
builder.Services.AddNytkaRethink();
builder.Services.AddNytkaNudges();
builder.Services.AddNytkaLabeling();
builder.Services.AddNytkaBatching();

var app = builder.Build();

// Validate settings before the migrator touches the database. The settings table may not exist yet, so
// this sees the environment and the defaults only. ValidateOnStart only runs in app.Run().
_ = app.Services.GetRequiredService<IOptions<NytkaOptions>>().Value;

// Only the options above are read at start; these two would otherwise fail at first use.
var startupSettings = app.Services.GetRequiredService<SettingsService>();
_ = startupSettings.Get(MemorySettings.EnabledKey);
_ = startupSettings.Get(SearchSettings.Key);

var connectionString = app.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings__Postgres is required.");
NytkaMigrations.Run(connectionString, app.Services.GetRequiredService<ILogger<DatabaseMigrator>>());

// The settings table exists from here on. Hosted services start in app.Run(), so their first read is safe.
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseNytkaAuth();
app.MapHealth();
app.MapWebRecorder();

var api = app.MapGroup("/api/v1").RequireNytkaAuth();
api.MapInfo();
api.MapChunks();
api.MapPhoneSegments();
api.MapConversations();
api.MapAudio();
api.MapStatus();
api.MapTranscriptions();
api.MapDiagnostics();
api.MapCoverage();
api.MapTokens();
api.MapPairing();
api.MapSettings();
api.MapTasks();
api.MapNotes();
api.MapToday();
api.MapMemories();
api.MapBackfill();
api.MapSearch();
api.MapAsk();
api.MapWebhooks();
api.MapPeople();
api.MapTags();
api.MapTopics();
api.MapRollups();
api.MapRelated();
api.MapImport();
api.MapBookmarks();
api.MapContext();
api.MapSpeech();
api.MapDigests();
api.MapExport();
api.MapObsidianExport();
api.MapVoice();
api.MapVoiceGroups();
api.MapTracks();
api.MapSituations();
api.MapReview();
api.MapBriefs();
api.MapCalendarFeed();
api.MapUsage();
api.MapQuality();
api.MapInsights();
api.MapNudges();
api.MapLabeling();
api.MapSummaryTemplates();
api.MapEvents();
app.MapNytkaMcp();

app.Run();

public partial class Program;
