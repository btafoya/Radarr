using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class CaptionAvailableSpecificationFixture : CoreTest<CaptionAvailableSpecification>
    {
        private RemoteMovie _remoteMovie;

        [SetUp]
        public void Setup()
        {
            _remoteMovie = new RemoteMovie
            {
                Movie = new Movie { MovieMetadata = new MovieMetadata { TmdbId = 603 } },
                Release = new ReleaseInfo { Title = "The.Matrix.1999.1080p.BluRay.x264-GROUP" }
            };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RequireCaptions).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionLanguage).Returns("en");
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionMatchMode).Returns(CaptionMatchMode.RejectUnmatched);
        }

        private void WithNames(params string[] names)
        {
            Mocker.GetMock<ICaptionAvailabilityService>()
                  .Setup(s => s.GetCaptionNames(603, "en"))
                  .Returns(names == null ? null : new HashSet<string>(names));
        }

        [Test]
        public void should_accept_when_disabled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RequireCaptions).Returns(false);

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
            Mocker.GetMock<ICaptionAvailabilityService>()
                  .Verify(s => s.GetCaptionNames(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_accept_when_lookup_unknown()
        {
            WithNames(null);
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_movie_has_no_captions()
        {
            WithNames();

            var result = Subject.IsSatisfiedBy(_remoteMovie, new());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.NoCaptionsAvailable);
        }

        [Test]
        public void should_accept_when_release_name_matches_ignoring_separators_and_case()
        {
            WithNames("the matrix 1999 1080p bluray x264 group");
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_captions_exist_but_name_does_not_match()
        {
            WithNames("the matrix 1999 720p webrip x264 other");

            var result = Subject.IsSatisfiedBy(_remoteMovie, new());

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(DownloadRejectionReason.NoCaptionNameMatch);
        }

        [Test]
        public void should_accept_unmatched_name_in_movie_level_mode()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionMatchMode).Returns(CaptionMatchMode.MovieLevel);
            WithNames("the matrix 1999 720p webrip x264 other");

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }
    }

    [TestFixture]
    public class CaptionNameNormalizerFixture
    {
        [TestCase("The.Matrix.1999.1080p.BluRay.x264-GROUP.srt", "the matrix 1999 1080p bluray x264 group")]
        [TestCase("The_Matrix 1999-1080p.mkv", "the matrix 1999 1080p")]
        [TestCase("  ", "")]
        [TestCase(null, "")]
        public void should_normalize(string input, string expected)
        {
            CaptionNameNormalizer.Normalize(input).Should().Be(expected);
        }
    }
}
