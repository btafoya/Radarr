using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Subtitles
{
    public interface ICaptionAvailabilityService
    {
        // true = captions exist, false = confirmed none, null = unknown (lookup failed / not configured)
        bool? HasCaptions(int tmdbId, string language);
    }

    public class OpenSubtitlesCaptionService : ICaptionAvailabilityService
    {
        private const string BaseUrl = "https://api.opensubtitles.com/api/v1";
        private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

        private readonly IHttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly ICached<bool?> _cache;
        private readonly Logger _logger;

        public OpenSubtitlesCaptionService(IHttpClient httpClient,
                                           IConfigService configService,
                                           ICacheManager cacheManager,
                                           Logger logger)
        {
            _httpClient = httpClient;
            _configService = configService;
            _cache = cacheManager.GetCache<bool?>(GetType());
            _logger = logger;
        }

        public bool? HasCaptions(int tmdbId, string language)
        {
            var apiKey = _configService.OpenSubtitlesApiKey;

            if (tmdbId <= 0 || string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            var languages = string.IsNullOrWhiteSpace(language) ? "en" : language.Trim().ToLowerInvariant();
            var key = $"{tmdbId}:{languages}";

            var cached = _cache.Find(key);

            if (cached.HasValue)
            {
                return cached;
            }

            try
            {
                var request = new HttpRequestBuilder(BaseUrl)
                    .Resource("/subtitles")
                    .AddQueryParam("tmdb_id", tmdbId)
                    .AddQueryParam("type", "movie")
                    .AddQueryParam("languages", languages)
                    .SetHeader("Api-Key", apiKey)
                    .Accept(HttpAccept.Json)
                    .WithRateLimit(0.5)
                    .Build();

                var response = _httpClient.Get<OpenSubtitlesSearchResource>(request);
                var found = response.Resource?.TotalCount > 0 || response.Resource?.Data?.Any() == true;

                _cache.Set(key, found, CacheTtl);

                return found;
            }
            catch (Exception ex)
            {
                // Fail open: never reject because the lookup itself failed.
                _logger.Warn(ex, "OpenSubtitles lookup failed for TMDb {0}; treating captions as unknown", tmdbId);
                return null;
            }
        }
    }

    public class OpenSubtitlesSearchResource
    {
        [JsonProperty("total_count")]
        public int TotalCount { get; set; }

        [JsonProperty("data")]
        public List<object> Data { get; set; }
    }
}
