# Caption matching via OpenSubtitles: research notes

Branch: `ccr-feab93e4-b2at1y`. Status: implemented, **uncompiled and untested**
(the cloud session had no `dotnet`). The OpenSubtitles API details below are
**unverified**: Context7 was not connected and the API docs host
(`opensubtitles.stoplight.io`) was blocked by the session's network policy.

## Goal
Don't download releases that have no matching caption in OpenSubtitles.
Matching is by release / file name, not just by movie.

## Findings about Radarr 7.1.1
- No caption/subtitle provider integration exists. `Extras/Subtitles` only
  imports subtitle files that already sit next to a movie.
- Release filtering lives in the decision engine:
  `NzbDrone.Core/DecisionEngine/Specifications/*`, each implementing
  `IDownloadDecisionEngineSpecification` (auto-registered via DI). Model:
  `HardcodeSubsSpecification`.
- Post-download checks live in
  `MediaFiles/MovieImport/Specifications/*` (`IImportDecisionEngineSpecification`).
- Before download, Radarr only knows the indexer release title, not the file
  names inside the release.
- Settings pattern: `IConfigService`/`ConfigService`,
  `Radarr.Api.V3/Config/IndexerConfigResource.cs`,
  `frontend/src/Settings/Indexers/Options/IndexerOptions.tsx`,
  `frontend/src/typings/Settings/IndexerOptions.ts`, `Localization/Core/en.json`.

## Decisions (from the user)
| Question | Answer |
|---|---|
| What is matched | Both: release title before grab, real file name at import |
| Strictness | Normalized exact (lowercase, drop extension, collapse separators) |
| No name match but movie has captions | Setting `CaptionMatchMode`: `RejectUnmatched` (default) or `MovieLevel` |
| Scope | Automatic and interactive search |

## Implementation map
- `NzbDrone.Core/Subtitles/OpenSubtitlesProxy.cs`: `ICaptionAvailabilityService.GetCaptionNames`,
  `CaptionNameNormalizer`. Paginates up to 5 pages, caches 24 h per TMDb ID + language,
  0.5 s rate limit, fails open (returns null) on any error or missing API key.
- `DecisionEngine/Specifications/CaptionAvailableSpecification.cs`: Temporary rejection;
  `NoCaptionsAvailable` (movie has none), `NoCaptionNameMatch` (names don't match).
- `MediaFiles/MovieImport/Specifications/CaptionNameSpecification.cs`: flags a
  mismatched downloaded file name for tracked downloads only. Skips manual imports,
  existing files, unknown lookups, and movies with no captions. No auto-blocklist.
- Settings: `RequireCaptions` (off by default), `CaptionLanguage` (default `en`),
  `CaptionMatchMode`, `OpenSubtitlesApiKey`.
- Tests: `CaptionAvailableSpecificationFixture` (incl. normalizer),
  `CaptionNameSpecificationFixture`.

## Unverified assumptions to check against the OpenSubtitles docs
1. Base URL `https://api.opensubtitles.com/api/v1`, endpoint `GET /subtitles`.
2. Auth: only an `Api-Key` header is sent. A `User-Agent` and/or login token
   may also be required. If so, every lookup fails open and nothing is rejected.
3. Query parameters: `tmdb_id`, `type=movie`, `languages`, `page`.
4. Response fields: `total_pages`, `data[].attributes.release`,
   `data[].attributes.files[].file_name`. A wrong name yields an empty set, which
   makes every release fail with `NoCaptionsAvailable`. **Do not enable
   Require Captions on a real library until this is confirmed.**
5. Rate limits for the chosen plan (one cached lookup per movie per 24 h).

## Known risks
- Exact name matching will reject many releases (uploaders name loosely; indexer titles
  can carry extra tags). `MovieLevel` mode is the escape hatch.
- Import-time rejection leaves the download in Activity for manual import.

## Next steps
1. `dotnet build` and `dotnet test --filter "Caption"`; frontend typecheck/lint.
2. Verify the API assumptions above; add `User-Agent`/auth if required.
3. Try against a real OpenSubtitles key with a handful of movies before enabling widely.
