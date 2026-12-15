using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Nytka.Server.Auth;
using Nytka.Server.WebRecorder;
using Nytka.Storage;

namespace Nytka.Server.Tests.Api;

/// <summary>
/// The page of the browser recorder (docs/how-to/web-recorder.md) on a bare host with the server's own auth
/// policy, so no database is needed: it is served without a token, with a policy that keeps the microphone's
/// page from talking to anyone else.
/// </summary>
public sealed class WebRecorderPageTests : IAsyncLifetime
{
    private WebApplication? _app;
    private HttpClient? _client;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddNytkaAuth();
        // The handler asks for these before it looks at the request; the page's requests carry no token, so no query is ever sent.
        builder.Services.Configure<NytkaOptions>(options => options.AdminToken = "unused");
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(new TokenStore(NpgsqlDataSource.Create("Host=unused")));
        _app = builder.Build();
        _app.UseNytkaAuth();
        _app.MapWebRecorder();
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    private HttpClient Client() => _client!;

    [Fact]
    public async Task The_page_needs_no_token_and_says_what_it_may_load()
    {
        var response = await Client().GetAsync("/record/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("connect-src 'self'", policy, StringComparison.Ordinal);
        Assert.Contains("frame-ancestors 'none'", policy, StringComparison.Ordinal);
        Assert.Contains("microphone=(self)", Assert.Single(response.Headers.GetValues("Permissions-Policy")), StringComparison.Ordinal);
        Assert.Contains("Nytka recorder", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_the_trailing_slash_the_page_redirects_so_relative_files_resolve()
    {
        var client = Client();

        var response = await client.GetAsync("/record");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/record/", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("app.js", "text/javascript")]
    [InlineData("worklet.js", "text/javascript")]
    [InlineData("sw.js", "text/javascript")]
    [InlineData("app.css", "text/css")]
    [InlineData("manifest.webmanifest", "application/manifest+json")]
    [InlineData("icon.svg", "image/svg+xml")]
    [InlineData("icon-192.png", "image/png")]
    [InlineData("icon-512.png", "image/png")]
    public async Task Each_file_is_served_with_its_type(string file, string type)
    {
        var response = await Client().GetAsync($"/record/{file}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(type, response.Content.Headers.ContentType?.MediaType);
    }

    [Theory]
    [InlineData("nothing.js")]
    [InlineData("package.json")]
    [InlineData("sub/app.js")]
    public async Task Anything_else_under_record_is_404(string file)
    {
        var response = await Client().GetAsync($"/record/{file}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_service_worker_caches_only_files_the_server_has()
    {
        var client = Client();
        var worker = await client.GetStringAsync("/record/sw.js");
        var shell = Regex.Match(worker, @"const SHELL = \[(?<list>[^\]]*)\]").Groups["list"].Value;
        var files = Regex.Matches(shell, "'(?<name>[^']*)'").Select(m => m.Groups["name"].Value).Where(name => name != "./").ToList();

        Assert.NotEmpty(files);
        foreach (var file in files)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/record/{file}")).StatusCode);
        }
    }

}
