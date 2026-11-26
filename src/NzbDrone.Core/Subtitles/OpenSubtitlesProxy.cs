using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Subtitles
{
    public interface ICaptionAvailabilityService
    {
        // Normalized release/file names that have captions on OpenSubtitles for the movie.
        // Empty = confirmed none, null = unknown (lookup failed / not configured).
        HashSet<string> GetCaptionNames(int tmdbId, string language);
    }

    public static class CaptionNameNormalizer
    {
        private static readonly Regex Extension = new Regex(@"\.(srt|sub|ass|ssa|vtt|idx|mkv|mp4|m4v|avi|ts|m2ts|wmv|nzb|torrent)$",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex Separators = new Regex(@"[^a-z0-9]+", RegexOptions.Compiled);

        public static string Normalize(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var stripped = Extension.Replace(name.Trim().ToLowerInvariant(), string.Empty);

            return Separators.Replace(stripped, " ").Trim();
        }
    }

    public class OpenSubtitlesCaptionService : ICaptionAvailabilityService
    {
        private const string BaseUrl = "https://api.opensubtitles.com/api/v1";
        private const int MaxPages = 5;
        private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

        private readonly IHttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly ICached<HashSet<string>> _cache;
        private readonly Logger _logger;

        public OpenSubtitlesCaptionService(IHttpClient httpClient,
                                           IConfigService configService,
                                           ICacheManager cacheManager,
                                           Logger logger)
        {
            _httpClient = httpClient;
            _configService = configService;
            _cache = cacheManager.GetCache<HashSet<string>>(GetType());
            _logger = logger;
        }

        public HashSet<string> GetCaptionNames(int tmdbId, string language)
        {
            var apiKey = _configService.OpenSubtitlesApiKey;

            if (tmdbId <= 0 || string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            var languages = string.IsNullOrWhiteSpace(language) ? "en" : language.Trim().ToLowerInvariant();
            var key = $"{tmdbId}:{languages}";

            var cached = _cache.Find(key);

            if (cached != null)
            {
                return cached;
            }

            try
            {
                var names = new HashSet<string>();
                var page = 1;
                var totalPages = 1;

                while (page <= totalPages && page <= MaxPages)
                {
                    var request = new HttpRequestBuilder(BaseUrl)
                        .Resource("/subtitles")
                        .AddQueryParam("languages", languages)
                        .AddQueryParam("page", page)
                        .AddQueryParam("tmdb_id", tmdbId)
                        .AddQueryParam("type", "movie")
                        .SetHeader("Api-Key", apiKey)
                        .Accept(HttpAccept.Json)
                        .WithRateLimit(0.5)
                        .Build();

                    var resource = _httpClient.Get<OpenSubtitlesSearchResource>(request).Resource;

                    totalPages = resource?.TotalPages ?? 1;

                    foreach (var item in resource?.Data ?? new List<OpenSubtitlesItemResource>())
                    {
                        AddName(names, item.Attributes?.Release);

                        foreach (var file in item.Attributes?.Files ?? new List<OpenSubtitlesFileResource>())
                        {
                            AddName(names, file.FileName);
                        }
                    }

                    page++;
                }

                _cache.Set(key, names, CacheTtl);

                return names;
            }
            catch (Exception ex)
            {
                // Fail open: never reject because the lookup itself failed.
                _logger.Warn(ex, "OpenSubtitles lookup failed for TMDb {0}; treating captions as unknown", tmdbId);
                return null;
            }
        }

        private static void AddName(HashSet<string> names, string name)
        {
            var normalized = CaptionNameNormalizer.Normalize(name);

            if (normalized.Length > 0)
            {
                names.Add(normalized);
            }
        }
    }

    public class OpenSubtitlesSearchResource
    {
        [JsonProperty("total_pages")]
        public int TotalPages { get; set; }

        [JsonProperty("data")]
        public List<OpenSubtitlesItemResource> Data { get; set; }
    }

    public class OpenSubtitlesItemResource
    {
        [JsonProperty("attributes")]
        public OpenSubtitlesAttributesResource Attributes { get; set; }
    }

    public class OpenSubtitlesAttributesResource
    {
        [JsonProperty("release")]
        public string Release { get; set; }

        [JsonProperty("files")]
        public List<OpenSubtitlesFileResource> Files { get; set; }
    }

    public class OpenSubtitlesFileResource
    {
        [JsonProperty("file_name")]
        public string FileName { get; set; }
    }
}
