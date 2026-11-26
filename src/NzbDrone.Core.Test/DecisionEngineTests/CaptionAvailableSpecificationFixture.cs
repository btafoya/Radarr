using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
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
                Release = new ReleaseInfo()
            };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RequireCaptions).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionLanguage).Returns("en");
        }

        private void WithLookup(bool? result)
        {
            Mocker.GetMock<ICaptionAvailabilityService>()
                  .Setup(s => s.HasCaptions(603, "en"))
                  .Returns(result);
        }

        [Test]
        public void should_accept_when_disabled()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.RequireCaptions).Returns(false);

            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
            Mocker.GetMock<ICaptionAvailabilityService>()
                  .Verify(s => s.HasCaptions(It.IsAny<int>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_accept_when_captions_exist()
        {
            WithLookup(true);
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_when_no_captions()
        {
            WithLookup(false);
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_lookup_unknown()
        {
            WithLookup(null);
            Subject.IsSatisfiedBy(_remoteMovie, new()).Accepted.Should().BeTrue();
        }
    }
}
