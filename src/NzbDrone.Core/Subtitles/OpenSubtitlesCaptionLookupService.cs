using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.Subtitles
{
    public interface ICaptionLookupService
    {
        // All subtitles OpenSubtitles lists for the movie in the language. Null when unknown (no key / lookup failed).
        List<OpenSubtitle> GetSubtitles(int tmdbId, string imdbId, string language);
    }

    public class OpenSubtitle
    {
        public string Release { get; set; }
        public List<string> FileNames { get; set; }
        public bool HearingImpaired { get; set; }
        public int DownloadCount { get; set; }
    }

    public class OpenSubtitlesCaptionLookupService : ICaptionLookupService
    {
        private const string BaseUrl = "https://api.opensubtitles.com/api/v1";
        private const int MaxPages = 10;
        private static readonly TimeSpan CacheTtl = TimeSpan.FromHours(24);

        private readonly IHttpClient _httpClient;
        private readonly IConfigService _configService;
        private readonly ICached<List<OpenSubtitle>> _cache;
        private readonly Logger _logger;

        public OpenSubtitlesCaptionLookupService(IHttpClient httpClient, IConfigService configService, ICacheManager cacheManager, Logger logger)
        {
            _httpClient = httpClient;
            _configService = configService;
            _cache = cacheManager.GetCache<List<OpenSubtitle>>(GetType());
            _logger = logger;
        }

        public List<OpenSubtitle> GetSubtitles(int tmdbId, string imdbId, string language)
        {
            var apiKey = _configService.OpenSubtitlesApiKey;
            var imdbNumber = imdbId?.TrimStart('t');

            if (apiKey.IsNullOrWhiteSpace() || (tmdbId <= 0 && imdbNumber.IsNullOrWhiteSpace()))
            {
                return null;
            }

            try
            {
                // A throwing fetch isn't cached, so failures are retried on the next lookup
                return _cache.Get($"{tmdbId}:{imdbNumber}:{language}", () => Fetch(apiKey, tmdbId, imdbNumber, language), CacheTtl);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "OpenSubtitles lookup failed for TMDb {0}", tmdbId);

                return null;
            }
        }

        private List<OpenSubtitle> Fetch(string apiKey, int tmdbId, string imdbNumber, string language)
        {
            var subtitles = new List<OpenSubtitle>();
            var totalPages = 1;

            for (var page = 1; page <= totalPages && page <= MaxPages; page++)
            {
                // OpenSubtitles 301-redirects non-canonical URLs: params must be alphabetical and page=1 omitted
                var builder = new HttpRequestBuilder(BaseUrl)
                    .Resource("/subtitles")
                    .SetHeader("Api-Key", apiKey)
                    .Accept(HttpAccept.Json)
                    .WithRateLimit(0.25);

                if (tmdbId <= 0)
                {
                    builder.AddQueryParam("imdb_id", imdbNumber);
                }

                builder.AddQueryParam("languages", language);

                if (page > 1)
                {
                    builder.AddQueryParam("page", page);
                }

                if (tmdbId > 0)
                {
                    builder.AddQueryParam("tmdb_id", tmdbId);
                }

                builder.AddQueryParam("type", "movie");

                var resource = _httpClient.Get<OpenSubtitlesSearchResource>(builder.Build()).Resource;

                totalPages = resource?.TotalPages ?? 1;

                subtitles.AddRange((resource?.Data ?? new List<OpenSubtitlesItemResource>())
                    .Where(d => d.Attributes != null)
                    .Select(d => new OpenSubtitle
                    {
                        Release = d.Attributes.Release,
                        FileNames = d.Attributes.Files?.Select(f => f.FileName).ToList() ?? new List<string>(),
                        HearingImpaired = d.Attributes.HearingImpaired,
                        DownloadCount = d.Attributes.DownloadCount
                    }));
            }

            return subtitles;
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

        [JsonProperty("hearing_impaired")]
        public bool HearingImpaired { get; set; }

        [JsonProperty("download_count")]
        public int DownloadCount { get; set; }

        [JsonProperty("files")]
        public List<OpenSubtitlesFileResource> Files { get; set; }
    }

    public class OpenSubtitlesFileResource
    {
        [JsonProperty("file_name")]
        public string FileName { get; set; }
    }
}
