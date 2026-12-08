using System;
using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Subtitles
{
    [TestFixture]
    public class OpenSubtitlesCaptionLookupServiceFixture : CoreTest<OpenSubtitlesCaptionLookupService>
    {
        private const string Page = "{\"total_pages\":2,\"data\":[{\"attributes\":{\"release\":\"Armageddon.1998.1080p.BluRay.x265-YAWNTiC_eng\",\"hearing_impaired\":true,\"download_count\":7,\"files\":[{\"file_name\":\"a.srt\"}]}}]}";

        private readonly List<HttpRequest> _requests = new();

        [SetUp]
        public void Setup()
        {
            _requests.Clear();
            Mocker.SetConstant<ICacheManager>(Mocker.Resolve<CacheManager>());
            Mocker.GetMock<IConfigService>().SetupGet(s => s.OpenSubtitlesApiKey).Returns("key");

            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()))
                  .Callback<HttpRequest>(r => _requests.Add(r))
                  .Returns<HttpRequest>(r => new HttpResponse<OpenSubtitlesSearchResource>(new HttpResponse(r, new HttpHeader(), Page)));
        }

        [Test]
        public void should_request_all_pages_with_alphabetical_params()
        {
            var subtitles = Subject.GetSubtitles(95, "tt0120591", "en");

            subtitles.Should().HaveCount(2);
            subtitles[0].Release.Should().Be("Armageddon.1998.1080p.BluRay.x265-YAWNTiC_eng");
            subtitles[0].HearingImpaired.Should().BeTrue();
            subtitles[0].FileNames.Should().Equal("a.srt");

            _requests.Should().HaveCount(2);
            _requests[0].Url.Query.Should().Be("languages=en&tmdb_id=95&type=movie");
            _requests[1].Url.Query.Should().Be("languages=en&page=2&tmdb_id=95&type=movie");
            _requests[0].Headers.Get("Api-Key").Should().Be("key");
        }

        [Test]
        public void should_use_imdb_id_without_prefix_when_no_tmdb_id()
        {
            Subject.GetSubtitles(0, "tt0120591", "en");

            _requests[0].Url.Query.Should().Be("imdb_id=0120591&languages=en&type=movie");
        }

        [Test]
        public void should_cache_per_movie()
        {
            Subject.GetSubtitles(95, null, "en");
            Subject.GetSubtitles(95, null, "en");

            _requests.Should().HaveCount(2);
        }

        [Test]
        public void should_return_null_without_api_key()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.OpenSubtitlesApiKey).Returns("");

            Subject.GetSubtitles(95, null, "en").Should().BeNull();
            _requests.Should().BeEmpty();
        }

        [Test]
        public void should_return_null_and_not_cache_on_failure()
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()))
                  .Throws(new Exception("boom"));

            Subject.GetSubtitles(95, null, "en").Should().BeNull();
            Subject.GetSubtitles(95, null, "en").Should().BeNull();

            Mocker.GetMock<IHttpClient>().Verify(s => s.Get<OpenSubtitlesSearchResource>(It.IsAny<HttpRequest>()), Times.Exactly(2));
            ExceptionVerification.ExpectedWarns(2);
        }
    }
}
