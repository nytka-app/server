# Changelog

## [0.37.1](https://github.com/nytka-app/server/compare/v0.37.0...v0.37.1) (2026-12-15)


### Features

* accept text segments transcribed on the phone ([#352](https://github.com/nytka-app/server/issues/352)-[#355](https://github.com/nytka-app/server/issues/355)) ([#383](https://github.com/nytka-app/server/issues/383)) ([4dbe810](https://github.com/nytka-app/server/commit/4dbe8104dc833f9584e1e015bff9efcb2e35d054))
* **audio:** decode LC3 (codec 40) for the Friend pendant ([#380](https://github.com/nytka-app/server/issues/380)) ([5ee9ca0](https://github.com/nytka-app/server/commit/5ee9ca041bb685db0fdc91727272e6d69a98dc6f))
* browser recorder page at /record/ ([#266](https://github.com/nytka-app/server/issues/266), first slice) ([#381](https://github.com/nytka-app/server/issues/381)) ([c252a58](https://github.com/nytka-app/server/commit/c252a58dff66cdc57214b9cac5e05576510dd483))


### Bug Fixes

* **docs:** sourced comparison and impersonal status in the README ([#379](https://github.com/nytka-app/server/issues/379)) ([b0f5ba6](https://github.com/nytka-app/server/commit/b0f5ba6556095450aafd32c9f6480a562510c7e1))

## [0.37.0](https://github.com/nytka-app/server/compare/v0.36.10...v0.37.0) (2026-12-15)


### ⚠ BREAKING CHANGES

* **usage:** an engine stt.prices does not name is unknown, no longer free. Set Nytka__Stt__Prices to {"parakeet":{}} for a local engine, and Nytka__Prices__SourceUrl for the shared table.

### Features

* **usage:** no price ships in the server; read the shared price table or cost is unknown ([#370](https://github.com/nytka-app/server/issues/370)) ([ecdc990](https://github.com/nytka-app/server/commit/ecdc990b8fd9271f813f63885156240f8bd9ed87))


### Performance Improvements

* **build:** skip analyzers in dev builds, keep them in the gate ([78f4a5a](https://github.com/nytka-app/server/commit/78f4a5a728386d0cc1c1ea6ababcf27f9a006720))

## [0.36.10](https://github.com/nytka-app/server/compare/v0.36.9...v0.36.10) (2026-11-30)


### Bug Fixes

* **topics:** DueAsync computes membership once instead of per topic and conversation ([#361](https://github.com/nytka-app/server/issues/361)) ([0fa6dcc](https://github.com/nytka-app/server/commit/0fa6dccd520b1b2ab49f6d6efba66ed6a9c5f405))

## [0.36.9](https://github.com/nytka-app/server/compare/v0.36.8...v0.36.9) (2026-10-30)


### Features

* **labeling:** golden labels for who-spoke and boundaries ([#313](https://github.com/nytka-app/server/issues/313)) ([3f23713](https://github.com/nytka-app/server/commit/3f2371354cf5dfe17922fa89e36a462febd602d0))
* **quality:** nightly attribution metrics, short share and conversations per day ([#311](https://github.com/nytka-app/server/issues/311)) ([6225e7d](https://github.com/nytka-app/server/commit/6225e7dd344ecf09607b0ae15c1548e4b03a355d))
* **rethink:** derivation versions and the nightly re-think of derived layers ([#306](https://github.com/nytka-app/server/issues/306)) ([#318](https://github.com/nytka-app/server/issues/318)) ([4d89910](https://github.com/nytka-app/server/commit/4d899107d16c702bbee8ebff340ac12bd21df785))
* **situations:** stored situations, built per day, summarized one by one ([#304](https://github.com/nytka-app/server/issues/304)) ([#317](https://github.com/nytka-app/server/issues/317)) ([ca2340a](https://github.com/nytka-app/server/commit/ca2340a99547d6e47391d903375e0c5e3ddb156c))
* **tracks:** link speakers by meaning (link-speakers, track_links, tracks.meaning) ([#316](https://github.com/nytka-app/server/issues/316)) ([2e615d6](https://github.com/nytka-app/server/commit/2e615d6483b4ee35bda2c702c56df571bfefb612))
* **tracks:** name tracks from phone calls and the calendar ([#315](https://github.com/nytka-app/server/issues/315)) ([75c06b2](https://github.com/nytka-app/server/commit/75c06b267c3e243677d0cb274e60b5c87a25873b))
* **tracks:** speaker tracks stable across a day ([#314](https://github.com/nytka-app/server/issues/314)) ([16fae37](https://github.com/nytka-app/server/commit/16fae377f377b8bd1307297855fb040bf8f9ef0c))

## [0.36.8](https://github.com/nytka-app/server/compare/v0.36.7...v0.36.8) (2026-10-29)


### Performance Improvements

* build a conversation's playback stream once per burst, read only the chunk bodies a run uses ([#309](https://github.com/nytka-app/server/issues/309)) ([e53fe4b](https://github.com/nytka-app/server/commit/e53fe4ba9669636f34d919f2aabbd370bf78b2fa))

## [0.36.7](https://github.com/nytka-app/server/compare/v0.36.6...v0.36.7) (2026-10-27)


### Features

* **scenes:** say what the Timeline returns with timeline.scenes off ([#294](https://github.com/nytka-app/server/issues/294)) ([2f8187a](https://github.com/nytka-app/server/commit/2f8187a7852c787df8b798d783e0883e94093caf))

## [0.36.6](https://github.com/nytka-app/server/compare/v0.36.5...v0.36.6) (2026-10-26)


### Features

* **nudges:** GET /api/v1/nudges ([#290](https://github.com/nytka-app/server/issues/290)) ([5dc6cdc](https://github.com/nytka-app/server/commit/5dc6cdc5717b51cf9b10c0aa1d1aa3482d349365))
* **people:** POST /people/{id}/forget removes a person and what is built from their lines ([#289](https://github.com/nytka-app/server/issues/289)) ([8e3eaf0](https://github.com/nytka-app/server/commit/8e3eaf0dcb8a3a47ba0ba540d8b4a80a460e39fa)), closes [#222](https://github.com/nytka-app/server/issues/222)

## [0.36.5](https://github.com/nytka-app/server/compare/v0.36.4...v0.36.5) (2026-10-26)


### Bug Fixes

* **people:** a names run re-decides its conversation's pending suggestions ([#225](https://github.com/nytka-app/server/issues/225)) ([a7ba970](https://github.com/nytka-app/server/commit/a7ba9704f52dea64996d36bf819d8c1120188a8a))

## [0.36.4](https://github.com/nytka-app/server/compare/v0.36.3...v0.36.4) (2026-10-26)


### Bug Fixes

* **privacy:** classify conversations that are too short to summarize from their text ([#217](https://github.com/nytka-app/server/issues/217)) ([3f4f164](https://github.com/nytka-app/server/commit/3f4f164695ab50b8d7a5a74649c0de53dcde571d))
* **today:** open commitments and what is owed to the wearer carry over until done ([#215](https://github.com/nytka-app/server/issues/215)) ([8fa2363](https://github.com/nytka-app/server/commit/8fa2363ecb2875e1bc3a4400a17cab798ae4bc7c))

## [0.36.3](https://github.com/nytka-app/server/compare/v0.36.2...v0.36.3) (2026-10-26)


### Features

* **marks:** your salience mark on tasks, memories and notes survives every summary; notes cite their lines; "not me" re-judges memories ([#210](https://github.com/nytka-app/server/issues/210)) ([2baf8e4](https://github.com/nytka-app/server/commit/2baf8e4e5709d7377b7d6b437e8d85b0bb9f475b))
* **today:** GET /api/v1/today and /api/v1/timeline with evidence, picked by rule ([#211](https://github.com/nytka-app/server/issues/211)) ([7e7f89b](https://github.com/nytka-app/server/commit/7e7f89bafd4be3e3db83933f49d14472b2d0cd84))


### Bug Fixes

* **topics,rollups:** a 429 from the model waits instead of counting a failure; no rollups for periods before the first data ([#212](https://github.com/nytka-app/server/issues/212)) ([5cfaf15](https://github.com/nytka-app/server/commit/5cfaf1570f854b63e78c5e93ece3b0ea4c21b5c6))

## [0.36.2](https://github.com/nytka-app/server/compare/v0.36.1...v0.36.2) (2026-10-26)


### Features

* **privacy:** classify-memories gives memories from before the class a sensitivity, POST /api/v1/memories/classify ([#207](https://github.com/nytka-app/server/issues/207)) ([01e362c](https://github.com/nytka-app/server/commit/01e362c587217acb4d2202dad91762dd2a62fe7d))

## [0.36.1](https://github.com/nytka-app/server/compare/v0.36.0...v0.36.1) (2026-10-26)


### Features

* **bookmarks:** a bookmark near a cited line makes the task or memory vital, with markedAt as evidence ([#193](https://github.com/nytka-app/server/issues/193)) ([a03ac02](https://github.com/nytka-app/server/commit/a03ac026e1603d4f214a643e4907ac0c6ee3ce58))
* **calendar:** ?tasks=event writes commitments as VEVENTs with a link to where they were said ([#194](https://github.com/nytka-app/server/issues/194)) ([c24c807](https://github.com/nytka-app/server/commit/c24c807980f04d43ba163091200099d25b0b6534))
* **labeling:** labelling API, migration 0052 and the labeling token scope ([#195](https://github.com/nytka-app/server/issues/195)) ([6500fd3](https://github.com/nytka-app/server/commit/6500fd3f4ff438b278ac4c8b7fab86a6ecd46b4c))
* **related:** Earlier links from meaning plus a shared person or rare tag, GET /api/v1/related and get_related ([#197](https://github.com/nytka-app/server/issues/197)) ([99c71dc](https://github.com/nytka-app/server/commit/99c71dc1b7c22d29f610de3a9b50abd7dd7ff613))
* **topics:** topic pages per recurring tag or named person, GET /api/v1/topics, list_topics and get_topic ([#198](https://github.com/nytka-app/server/issues/198)) ([39b8938](https://github.com/nytka-app/server/commit/39b8938cba00cfe995137fa5b7c3ff79a9b32fb7))

## [0.36.0](https://github.com/nytka-app/server/compare/v0.35.0...v0.36.0) (2026-10-24)


### Features

* **privacy:** sensitivity class, filtered outside admin ([#191](https://github.com/nytka-app/server/issues/191)) ([9573305](https://github.com/nytka-app/server/commit/95733057c586b720e8a7318981655740c8203e58))


### Bug Fixes

* **backfill:** stop on a claude CLI error, retry a restarting server, show why an answer is invalid ([#192](https://github.com/nytka-app/server/issues/192)) ([a94fa98](https://github.com/nytka-app/server/commit/a94fa9804925a689035161c2166369af970e9c5d))

## [0.35.0](https://github.com/nytka-app/server/compare/v0.34.0...v0.35.0) (2026-10-24)


### Features

* **search:** vector search for Ask and search with pgvector and hybrid ranking (NYTKA-66) ([#178](https://github.com/nytka-app/server/issues/178)) ([0ec4ddf](https://github.com/nytka-app/server/commit/0ec4ddf804f57e55218d25b88152a0be5dc2f9fd))

## [0.34.0](https://github.com/nytka-app/server/compare/v0.33.0...v0.34.0) (2026-10-24)


### Features

* **ai:** backfill routes answered by the owner's model, memory re-check ([#186](https://github.com/nytka-app/server/issues/186)) ([b329eff](https://github.com/nytka-app/server/commit/b329effa418849b196b551b7ea4035372b8705b7))
* **ai:** Unknown speaker label, cited lines on memories and tasks, unconfirmed ungrounded memories ([#184](https://github.com/nytka-app/server/issues/184)) ([0af36d4](https://github.com/nytka-app/server/commit/0af36d40e7488783d006b02d410ac75ab563e270))
* **api:** segments carry voice, the label readers see for a raw provider label ([#188](https://github.com/nytka-app/server/issues/188)) ([443a8db](https://github.com/nytka-app/server/commit/443a8db9aa5ed394f698792059c2380068b7e494))
* **context:** screen, headphones, activity, now-playing and gain ranges with detail; rows refused on their own ([#189](https://github.com/nytka-app/server/issues/189)) ([c7da604](https://github.com/nytka-app/server/commit/c7da60461dd23e675f991c8341f89b33a9e86f28))
* **quality:** nightly quality metrics per local day, GET /api/v1/quality and get_quality ([#187](https://github.com/nytka-app/server/issues/187)) ([cd1883d](https://github.com/nytka-app/server/commit/cd1883de43219f1d2b3c2b2d418fe21cbbedbbfd))
* **webhooks:** omi payload format for webhooks ([#177](https://github.com/nytka-app/server/issues/177)) ([70e3aa6](https://github.com/nytka-app/server/commit/70e3aa6c367619f53eb35655f3f3a9474b1e7096))

## [0.33.0](https://github.com/nytka-app/server/compare/v0.32.0...v0.33.0) (2026-10-23)


### Features

* **ai:** salience on extracted items, fact expiry, media out of summaries and digests, noise flag ([#180](https://github.com/nytka-app/server/issues/180)) ([c1eaca9](https://github.com/nytka-app/server/commit/c1eaca9ed2e28ba15ca8ee4e5ff043ea1f7425bf))
* codec registry; codecs in /api/v1/info (NYTKA-120) ([#173](https://github.com/nytka-app/server/issues/173)) ([b74db9e](https://github.com/nytka-app/server/commit/b74db9e1acaaad02d4622c21c09c8f3b8cd1f371))
* **people:** entity check on names, Voice n instead of raw labels, cards for repeated voices ([#182](https://github.com/nytka-app/server/issues/182)) ([5cf9f29](https://github.com/nytka-app/server/commit/5cf9f2909736f7f5577ac2af1ae2e8c94d2fa49a))
* **summaries:** templates by kind of conversation (NYTKA-82) ([#176](https://github.com/nytka-app/server/issues/176)) ([0577a9e](https://github.com/nytka-app/server/commit/0577a9e7c5e9e8c709061e00bedd74597f9d9724))
* **transcript:** paid pass and atomic swap with manual upgrade route (NYTKA-133) ([#175](https://github.com/nytka-app/server/issues/175)) ([dd77d53](https://github.com/nytka-app/server/commit/dd77d5355b370211ef3a0fc502d8ae21e3b20dad))
* **voice:** verdicts for lines over 30 s, rematch from stored audio, wearer confidence ([#179](https://github.com/nytka-app/server/issues/179)) ([cc97c21](https://github.com/nytka-app/server/commit/cc97c21250a7afb8e38da491d59ab41a86798a38))

## [0.32.0](https://github.com/nytka-app/server/compare/v0.31.0...v0.32.0) (2026-10-22)


### Features

* **import:** restore Nytka's own export (NYTKA-87) ([#168](https://github.com/nytka-app/server/issues/168)) ([944688b](https://github.com/nytka-app/server/commit/944688bd0c090999c49d755870c4c41e9732f1ff))
* **stt:** direct Soniox client with your own key, context once (NYTKA-132) ([#171](https://github.com/nytka-app/server/issues/171)) ([69a5ef8](https://github.com/nytka-app/server/commit/69a5ef8b24b8a99cf2c896e3acb047f88d91ffa0))
* **tasks:** duplicate tasks across conversations join the open one or wait for review ([#169](https://github.com/nytka-app/server/issues/169)) ([7b8a512](https://github.com/nytka-app/server/commit/7b8a51260d49e64177d15bd7429190e9fbfa4822))


### Bug Fixes

* validate Memories__Enabled and Search__Dictionary at start ([#170](https://github.com/nytka-app/server/issues/170)) ([9669f9d](https://github.com/nytka-app/server/commit/9669f9dd608d404d00e0cf93d2f72a989bdf9618))

## [0.31.0](https://github.com/nytka-app/server/compare/v0.30.0...v0.31.0) (2026-10-21)


### Features

* **stt:** batch rules as settings; short batches wait for the next speech ([#165](https://github.com/nytka-app/server/issues/165)) ([f3ef63a](https://github.com/nytka-app/server/commit/f3ef63a47ab457422b02d8bb49896c8a2d5ad3c4))

## [0.30.0](https://github.com/nytka-app/server/compare/v0.29.0...v0.30.0) (2026-10-21)


### Features

* **usage:** transcription ledger, GET /api/v1/usage and a monthly budget ([#163](https://github.com/nytka-app/server/issues/163)) ([fad35e6](https://github.com/nytka-app/server/commit/fad35e6cddb097af45a2e5093df23ff71a4333d5))

## [0.29.0](https://github.com/nytka-app/server/compare/v0.28.0...v0.29.0) (2026-10-20)


### Features

* **people:** auto-apply sure name suggestions, with undo ([#159](https://github.com/nytka-app/server/issues/159)) ([82d089f](https://github.com/nytka-app/server/commit/82d089f68ba1a4f5205a48d3980d49b65446d083))
* **review:** clips and context lines on review items ([#160](https://github.com/nytka-app/server/issues/160)) ([f9c52ed](https://github.com/nytka-app/server/commit/f9c52ed7b0984992ee77b66be5b1a7dc8165bd8e))


### Bug Fixes

* **export:** unique Obsidian file names and export standalone tasks ([#153](https://github.com/nytka-app/server/issues/153)) ([f76c63b](https://github.com/nytka-app/server/commit/f76c63bcc0a7efbe06a108382a7402991118772b))
* **import:** avoid 500 on huge SRT/VTT hours and unbounded Ogg packet reads ([#150](https://github.com/nytka-app/server/issues/150)) ([ada1cd2](https://github.com/nytka-app/server/commit/ada1cd269fb13069c1bdc4981d9550ec30aab5f2))
* keep webhook URLs out of logs; iCal feed headers; due tasks as VTODO ([#154](https://github.com/nytka-app/server/issues/154)) ([b1104a3](https://github.com/nytka-app/server/commit/b1104a3066e32520ed9217f0be13e55e8244d545))
* refuse import times outside the chunk format's range; a process-session that cannot read its chunks stops retrying ([#152](https://github.com/nytka-app/server/issues/152)) ([013aa08](https://github.com/nytka-app/server/commit/013aa08719bec9923ca8ed7ed7a92c200c6e4540))

## [0.28.0](https://github.com/nytka-app/server/compare/v0.27.0...v0.28.0) (2026-10-20)


### Miscellaneous Chores

* release 0.28.0 ([#156](https://github.com/nytka-app/server/issues/156)) ([26464ea](https://github.com/nytka-app/server/commit/26464eac09902227b83d35ef8d15a8eebef57839))

## [0.27.0](https://github.com/nytka-app/server/compare/v0.26.0...v0.27.0) (2026-10-20)


### Features

* **people:** respell a renamed or merged person's name in generated text ([#143](https://github.com/nytka-app/server/issues/143)) ([8839523](https://github.com/nytka-app/server/commit/8839523b4d290a4e766791f527173b8adcd33a91))
* promise ledger, GET /people/{id}/ledger and get_ledger ([#144](https://github.com/nytka-app/server/issues/144)) ([4d9e5bf](https://github.com/nytka-app/server/commit/4d9e5bf00efa62ac9f683ec428ef6fad7cf3c836))
* **tasks:** create a task by hand and give it a due date ([#145](https://github.com/nytka-app/server/issues/145)) ([487f777](https://github.com/nytka-app/server/commit/487f7774953cf134581561585933e660c86bbc29))


### Bug Fixes

* **people:** name respelling no longer rewrites common lowercase words ([#148](https://github.com/nytka-app/server/issues/148)) ([7d05caf](https://github.com/nytka-app/server/commit/7d05cafa33be1c5ac47454469c0326619aa7622e))
* retry failed transcription batches and add POST /transcriptions/retry ([#147](https://github.com/nytka-app/server/issues/147)) ([8ef4469](https://github.com/nytka-app/server/commit/8ef4469b1d1f8c65b7c44afb235c78f9a8ea7653))

## [0.26.0](https://github.com/nytka-app/server/compare/v0.25.0...v0.26.0) (2026-10-18)


### Features

* iCal feed of the calendar's events at /api/v1/calendar.ics (NYTKA-78) ([#126](https://github.com/nytka-app/server/issues/126)) ([0129ca0](https://github.com/nytka-app/server/commit/0129ca0fb15f820731654cd5daf4f4af122b5989))
* import transcript (SRT, VTT, TXT) and audio files (NYTKA-69) ([#125](https://github.com/nytka-app/server/issues/125)) ([5705328](https://github.com/nytka-app/server/commit/5705328ae91764b18e502ed15b149ffe0cdada94))
* Markdown export for Obsidian (NYTKA-79) ([#128](https://github.com/nytka-app/server/issues/128)) ([c5cfe19](https://github.com/nytka-app/server/commit/c5cfe197c3e1914ab844d06eadf736f655353e80))
* one-command install and a no-key local profile (NYTKA-54, NYTKA-70) ([#127](https://github.com/nytka-app/server/issues/127)) ([c53e855](https://github.com/nytka-app/server/commit/c53e85515de296a4e634b8cec0c24a888b4b5097))
* QR pairing endpoint that mints an admin token (NYTKA-71) ([#124](https://github.com/nytka-app/server/issues/124)) ([3a6a225](https://github.com/nytka-app/server/commit/3a6a2256e878a32327b0d9ab83a08c9485438125))
* skip a task that matches an open one from an earlier conversation ([#118](https://github.com/nytka-app/server/issues/118)) ([53bfc93](https://github.com/nytka-app/server/commit/53bfc93a41d0a5bf09b5c7a4251e839e9c1c742e))

## [0.25.0](https://github.com/nytka-app/server/compare/v0.24.0...v0.25.0) (2026-10-06)


### Features

* keep what others promise the wearer as waiting_on tasks ([#115](https://github.com/nytka-app/server/issues/115)) ([4d3f742](https://github.com/nytka-app/server/commit/4d3f742cde5e3b92047a80d554f423a2945cd3b3))

## [0.24.0](https://github.com/nytka-app/server/compare/v0.23.0...v0.24.0) (2026-10-06)


### Features

* classify task candidates as commitment, idea, advice or noise ([#113](https://github.com/nytka-app/server/issues/113)) ([62b50db](https://github.com/nytka-app/server/commit/62b50dbbac56912c7b2781f03234a489732e6325))

## [0.23.0](https://github.com/nytka-app/server/compare/v0.22.0...v0.23.0) (2026-10-06)


### Features

* segment.created webhook event ([#111](https://github.com/nytka-app/server/issues/111)) ([feff6e1](https://github.com/nytka-app/server/commit/feff6e1e0f386933d9e989879f72e7d630f9940f))

## [0.22.0](https://github.com/nytka-app/server/compare/v0.21.0...v0.22.0) (2026-10-05)


### Features

* classify speech as person, media or call (Speech kind S-3) ([#109](https://github.com/nytka-app/server/issues/109)) ([422698d](https://github.com/nytka-app/server/commit/422698da55132f8c2ec21210e3b9a2b01ee025f9))
* context ranges from the phone (Speech kind S-2) ([#104](https://github.com/nytka-app/server/issues/104)) ([11c3b3b](https://github.com/nytka-app/server/commit/11c3b3b4447eb6b77d0b9609e10b431d28b70f1c))
* media and calls stop feeding the people features (Speech kind S-4) ([#108](https://github.com/nytka-app/server/issues/108)) ([ca0377d](https://github.com/nytka-app/server/commit/ca0377d8ca283c7a6799a02d0a74487f4df8eaf3))
* review inbox kind and evaluation route for speech kind (Speech kind S-5) ([#107](https://github.com/nytka-app/server/issues/107)) ([635ec28](https://github.com/nytka-app/server/commit/635ec28ec43d5ae43c7cb64235d3413a4260bcbe))
* speech kinds, marks and the rule (Speech kind S-1) ([#103](https://github.com/nytka-app/server/issues/103)) ([6df366d](https://github.com/nytka-app/server/commit/6df366d7b6afe2bec47f8a3b82cd42e72b54ae32))

## [0.21.0](https://github.com/nytka-app/server/compare/v0.20.0...v0.21.0) (2026-10-05)


### Features

* stricter name evidence and accept every suggestion for one name ([#99](https://github.com/nytka-app/server/issues/99)) ([953b6ce](https://github.com/nytka-app/server/commit/953b6cec979976cf1f82dff01b42826c01142c05))

## [0.20.0](https://github.com/nytka-app/server/compare/v0.19.0...v0.20.0) (2026-10-05)


### Features

* proposed tags for people, and the tags docs (T-5, T-7) ([#97](https://github.com/nytka-app/server/issues/97)) ([6431572](https://github.com/nytka-app/server/commit/64315724e985563bf23895c4478af99e6b278890))

## [0.19.0](https://github.com/nytka-app/server/compare/v0.18.0...v0.19.0) (2026-10-05)


### Features

* roles in name suggestions for people known by what they do (T-6) ([#94](https://github.com/nytka-app/server/issues/94)) ([af77bad](https://github.com/nytka-app/server/commit/af77badc3289d5497c1cf3b827460b713da2588f))

## [0.18.0](https://github.com/nytka-app/server/compare/v0.17.0...v0.18.0) (2026-10-05)


### Features

* proposed tags for conversations and a tag kind in the review inbox (T-4) ([#91](https://github.com/nytka-app/server/issues/91)) ([e54f9d7](https://github.com/nytka-app/server/commit/e54f9d7a2d6ecbd5a1e5876b22d8f4ab12fa641b))
* tag filter in search and MCP tags (T-2) ([#93](https://github.com/nytka-app/server/issues/93)) ([281d52b](https://github.com/nytka-app/server/commit/281d52b60e07cfc0733a52f18f0fd9902537e021))

## [0.17.0](https://github.com/nytka-app/server/compare/v0.16.0...v0.17.0) (2026-10-05)


### Features

* tags in the export (T-3) ([#89](https://github.com/nytka-app/server/issues/89)) ([9444f6a](https://github.com/nytka-app/server/commit/9444f6a4d297b4efd4f285e14dbd42a84188bea1))
* tags on conversations and people with filters (T-1) ([#87](https://github.com/nytka-app/server/issues/87)) ([59fa1b0](https://github.com/nytka-app/server/commit/59fa1b02ca17bef06436c764f3f7f759e3acf5bc))


### Bug Fixes

* reject non-names and require the name in the evidence line when suggesting names ([#90](https://github.com/nytka-app/server/issues/90)) ([543bd16](https://github.com/nytka-app/server/commit/543bd1676a5c7f969a52e19f32104fd4971fa64f))

## [0.16.0](https://github.com/nytka-app/server/compare/v0.15.0...v0.16.0) (2026-10-05)


### Features

* backfill name suggestions and facts for conversations summarized before People ([#84](https://github.com/nytka-app/server/issues/84)) ([7b20a7f](https://github.com/nytka-app/server/commit/7b20a7f906f649d6a027313557f8fb7b7ac91bc2))


### Bug Fixes

* show the AI title in the review inbox when a conversation has no manual title ([#85](https://github.com/nytka-app/server/issues/85)) ([5f1115d](https://github.com/nytka-app/server/commit/5f1115d088d656e243b0d3b4858cb1a7f2b55bc2))

## [0.15.0](https://github.com/nytka-app/server/compare/v0.14.0...v0.15.0) (2026-10-05)


### Features

* calendar feed, pre-meeting briefs and brief.ready (People P-9) ([#78](https://github.com/nytka-app/server/issues/78)) ([9b649f9](https://github.com/nytka-app/server/commit/9b649f9fc72480c0369da39b573e1cd329faa843))
* export people, facts and task persons; document People (People P-10) ([#80](https://github.com/nytka-app/server/issues/80)) ([7d87576](https://github.com/nytka-app/server/commit/7d8757659c9038e6b46491987c3a7e794fde0961))
* last seen and fact count on the people list, review and briefs feature flags ([#81](https://github.com/nytka-app/server/issues/81)) ([8aa74de](https://github.com/nytka-app/server/commit/8aa74de2a3eea3d89447f42ef8159a066f99d263))
* review inbox for name suggestions, voice matches and wearer labels (People P-8) ([#77](https://github.com/nytka-app/server/issues/77)) ([7175d13](https://github.com/nytka-app/server/commit/7175d134a8a66156b1ee93cc2460b19800238fde))

## [0.14.0](https://github.com/nytka-app/server/compare/v0.13.0...v0.14.0) (2026-10-04)


### Features

* facts about people with a server-set basis (People P-3) ([#72](https://github.com/nytka-app/server/issues/72)) ([86452fb](https://github.com/nytka-app/server/commit/86452fb15c60c7c0d18c89c19a9be8d0537277ef))
* name suggestions from what voices say about themselves (People P-2) ([#73](https://github.com/nytka-app/server/issues/73)) ([d081b8b](https://github.com/nytka-app/server/commit/d081b8b82394a80436dd81132a4e022ee500cfce))
* person page, MCP tools and people in search (People P-5) ([#75](https://github.com/nytka-app/server/issues/75)) ([9a19cf7](https://github.com/nytka-app/server/commit/9a19cf756f0978a746b857e9782cea1a21a1bcb1))
* voice groups and voiceprints, Layer 2 server core (People P-6) ([#71](https://github.com/nytka-app/server/issues/71)) ([5ec3530](https://github.com/nytka-app/server/commit/5ec35305b8a62881c59e89f2218cd81a18684c64))
* Who is this? cards and their audio clips (People P-7) ([#76](https://github.com/nytka-app/server/issues/76)) ([7ee582e](https://github.com/nytka-app/server/commit/7ee582e33e55056ba878cd348e09ad2ab6fd5d51))

## [0.13.0](https://github.com/nytka-app/server/compare/v0.12.0...v0.13.0) (2026-10-04)


### Features

* **people:** tasks owed to a person ([#69](https://github.com/nytka-app/server/issues/69)) ([d05c6cc](https://github.com/nytka-app/server/commit/d05c6ccb964b16b052cb7ce4d65e2f47dd084633))
* person on a segment, person note and the label rule (People P-1) ([#68](https://github.com/nytka-app/server/issues/68)) ([74e6a07](https://github.com/nytka-app/server/commit/74e6a07d19fb26a8436a54837c268d6d74db85c0))

## [0.12.0](https://github.com/nytka-app/server/compare/v0.11.0...v0.12.0) (2026-10-04)


### Features

* label segments by the wearer's voice in transcribe (voice S-V) ([#63](https://github.com/nytka-app/server/issues/63)) ([bc821f8](https://github.com/nytka-app/server/commit/bc821f8e007d72d295043c964bb8834dfaee6fa0))
* voice routes, segment marks and isUserSource (voice S-A) ([#65](https://github.com/nytka-app/server/issues/65)) ([41cd727](https://github.com/nytka-app/server/commit/41cd727cd10fbbaa9ca466e9d79d156c8f91338c))

## [0.11.0](https://github.com/nytka-app/server/compare/v0.10.0...v0.11.0) (2026-10-04)


### Features

* coverage report for the no-loss wear test ([#60](https://github.com/nytka-app/server/issues/60)) ([b1671d3](https://github.com/nytka-app/server/commit/b1671d388f2f65ff30942fa12f7b5896d7f0607e))
* full export of Nytka data as NDJSON ([#59](https://github.com/nytka-app/server/issues/59)) ([42a7992](https://github.com/nytka-app/server/commit/42a79924dd0bae18a806414707aee677efe0f983))
* speaker fingerprints with TitaNet-small (voice S-M) ([#62](https://github.com/nytka-app/server/issues/62)) ([3cc3a9b](https://github.com/nytka-app/server/commit/3cc3a9be77de1e544ecd3091a686cf96d323d0fa))

## [0.10.0](https://github.com/nytka-app/server/compare/v0.9.0...v0.10.0) (2026-10-04)


### Features

* cleaner tasks and memories from the prompts, and get_conversation paging ([#53](https://github.com/nytka-app/server/issues/53)) ([5364cbe](https://github.com/nytka-app/server/commit/5364cbe44f639f6dd0831b0bd7e7d5804a0d7645))

## [0.9.0](https://github.com/nytka-app/server/compare/v0.8.1...v0.9.0) (2026-09-30)


### Features

* daily digest ([#51](https://github.com/nytka-app/server/issues/51)) ([1af0f4d](https://github.com/nytka-app/server/commit/1af0f4d0de3b4aa391d0f628c2191ecbb3aec3cf))

## [0.8.1](https://github.com/nytka-app/server/compare/v0.8.0...v0.8.1) (2026-09-30)


### Bug Fixes

* **audio:** split playback runs on drift, not on single-frame spacing ([#49](https://github.com/nytka-app/server/issues/49)) ([92e4fd0](https://github.com/nytka-app/server/commit/92e4fd0824765020302be820e644d71553f8d55c))

## [0.8.0](https://github.com/nytka-app/server/compare/v0.7.0...v0.8.0) (2026-09-30)


### Features

* ask a question of your history with numbered sources (v0.8, S-A) ([#46](https://github.com/nytka-app/server/issues/46)) ([2c075ba](https://github.com/nytka-app/server/commit/2c075bab43096a983bba30f5b3ae7a4a07622256))
* bookmarks (v0.8, track S-B) ([#45](https://github.com/nytka-app/server/issues/45)) ([061a400](https://github.com/nytka-app/server/commit/061a40068bd2af5b5acf375d7b4bcef47eddc109))
* import an Omi export (v0.7) ([#47](https://github.com/nytka-app/server/issues/47)) ([72f6c90](https://github.com/nytka-app/server/commit/72f6c9050462406e6b4c181370f6c28aa7f21d79))
* playback audio and index routes (v0.8 S-P) ([#44](https://github.com/nytka-app/server/issues/44)) ([2f63e47](https://github.com/nytka-app/server/commit/2f63e47e6f26e19163aefcfaf07ca7601d892de2))

## [0.7.0](https://github.com/nytka-app/server/compare/v0.6.0...v0.7.0) (2026-09-30)


### Features

* drop audio captured inside mute windows before transcription ([#41](https://github.com/nytka-app/server/issues/41)) ([49f6fb3](https://github.com/nytka-app/server/commit/49f6fb36add948d54788f100176dc8d0162da9f7))

## [0.6.0](https://github.com/nytka-app/server/compare/v0.5.0...v0.6.0) (2026-09-30)


### Features

* **ai:** local time, tighter tasks and memories, brief summaries for short talk ([#39](https://github.com/nytka-app/server/issues/39)) ([1b7d5df](https://github.com/nytka-app/server/commit/1b7d5dffba2784a4c840119ea7f6be6a2f7ce149))
* **server:** list unnamed voices, merge people, forget voiceprints (v0.6) ([#38](https://github.com/nytka-app/server/issues/38)) ([9620c0b](https://github.com/nytka-app/server/commit/9620c0b8685f1306daf8817d82ea0cf0246d761b))


### Bug Fixes

* **audio:** past the 30 s soft cap, close a batch only at a pause of 1 s or more ([#37](https://github.com/nytka-app/server/issues/37)) ([20f6c54](https://github.com/nytka-app/server/commit/20f6c5483a6ca3bb68ca5056dcfe5df4e2cc57c1))

## [0.5.0](https://github.com/nytka-app/server/compare/v0.4.1...v0.5.0) (2026-09-29)


### Features

* **server:** keep speaker_id and is_user, name voices as people (v0.6) ([#35](https://github.com/nytka-app/server/issues/35)) ([9fbf156](https://github.com/nytka-app/server/commit/9fbf156555d314eeb47d5ec76dfaf96fe53df00e))

## [0.4.1](https://github.com/nytka-app/server/compare/v0.4.0...v0.4.1) (2026-09-29)


### Bug Fixes

* **pipeline:** bound process-session runs by audio, and always make progress ([#30](https://github.com/nytka-app/server/issues/30)) ([348b88f](https://github.com/nytka-app/server/commit/348b88fbe5476a0307ba91aa11edd97357403d1e))

## [0.4.0](https://github.com/nytka-app/server/compare/v0.3.0...v0.4.0) (2026-09-29)


### Features

* **server:** full-text search with the Ukrainian dictionary (v0.4 track G) ([#28](https://github.com/nytka-app/server/issues/28)) ([b7cb14f](https://github.com/nytka-app/server/commit/b7cb14fef2b85c1516a7b98787dfde34e64caa0d))
* **server:** memories extraction, API and MCP tool (v0.4 track F) ([#26](https://github.com/nytka-app/server/issues/26)) ([442ea79](https://github.com/nytka-app/server/commit/442ea790bdee2046d2cce93fc7c487454f4527cd))
* **server:** named tokens with scopes and the settings service (v0.2 track A) ([#23](https://github.com/nytka-app/server/issues/23)) ([c959d9f](https://github.com/nytka-app/server/commit/c959d9fb45c42232f59ca3a860d1bc31dcfe8561))
* **server:** offline sync priority, conversation merge, offline-sync feature (v0.3 track 5) ([#25](https://github.com/nytka-app/server/issues/25)) ([a3d864d](https://github.com/nytka-app/server/commit/a3d864d0d897ed92f6f027d098d8a153c5e3caaa))
* **server:** read-only MCP endpoint (v0.2 track C) ([#24](https://github.com/nytka-app/server/issues/24)) ([f351228](https://github.com/nytka-app/server/commit/f351228ef01f974003b5d263e5a2f62a5a868e6a))
* **server:** v0.2 AI layer, tasks API and speaker labels (track B) ([#22](https://github.com/nytka-app/server/issues/22)) ([e4777d8](https://github.com/nytka-app/server/commit/e4777d8fc0cef9ff682f39572c59d2fabdca1e3a))
* **server:** v0.2 S1 server skeleton (hooks, lanes, migrations 0003/0004, seams) ([#18](https://github.com/nytka-app/server/issues/18)) ([24c13f6](https://github.com/nytka-app/server/commit/24c13f6292825bcd4de26073f4f6219e02228036))
* **server:** v0.4 S3 migrations 0006 memories and 0008 webhooks ([#20](https://github.com/nytka-app/server/issues/20)) ([978941b](https://github.com/nytka-app/server/commit/978941b8a71742fdfcb42fbb620af87137a46a32))
* **server:** v0.4 track H outgoing webhooks ([#27](https://github.com/nytka-app/server/issues/27)) ([aa07fc0](https://github.com/nytka-app/server/commit/aa07fc0aa239c7b177715c99b72178c01b21385a))


### Bug Fixes

* **server:** summaries ignore stale results; merges queue a new summary (v0.3 track 5 follow-up) ([#29](https://github.com/nytka-app/server/issues/29)) ([a38c1bb](https://github.com/nytka-app/server/commit/a38c1bb7b6b81d0ea1ec4602844fdbf19c9a673b))

## [0.3.0](https://github.com/nytka-app/server/compare/v0.2.0...v0.3.0) (2026-09-29)


### Features

* **pipeline:** cut batches at pauses instead of at 30 s of speech ([#12](https://github.com/nytka-app/server/issues/12)) ([750cec1](https://github.com/nytka-app/server/commit/750cec10c772ee540307aec921142a970c0e647f))

## [0.2.0](https://github.com/nytka-app/server/compare/v0.1.0...v0.2.0) (2026-09-29)


### Features

* **server:** accept diagnostics samples from the app ([#10](https://github.com/nytka-app/server/issues/10)) ([96e15ba](https://github.com/nytka-app/server/commit/96e15bab68d7912bb92cefba5c9fb125d39a9991))

## 0.1.0 (2026-09-29)


### ⚠ BREAKING CHANGES

* Nytka server v0.1 ([#7](https://github.com/nytka-app/server/issues/7))

### Features

* Nytka server v0.1 ([#7](https://github.com/nytka-app/server/issues/7)) ([83af94a](https://github.com/nytka-app/server/commit/83af94a0993d6cb887f497edaf3e8014670371e5))


### Bug Fixes

* **release:** start at 0.1.0 ([#8](https://github.com/nytka-app/server/issues/8)) ([f98d40a](https://github.com/nytka-app/server/commit/f98d40a5d26c052140b7cc020e33368f43c7f79b))
