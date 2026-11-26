using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.MovieImport;
using NzbDrone.Core.MediaFiles.MovieImport.Specifications;
using NzbDrone.Core.Movies;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.MovieImport.Specifications
{
    [TestFixture]
    public class CaptionNameSpecificationFixture : CoreTest<CaptionNameSpecification>
    {
        private LocalMovie _localMovie;
        private DownloadClientItem _item;

        [SetUp]
        public void Setup()
        {
            _localMovie = new LocalMovie
            {
                Movie = new Movie { MovieMetadata = new MovieMetadata { TmdbId = 603 } },
                Path = Path.Combine("downloads", "The.Matrix.1999.1080p.BluRay.x264-GROUP.mkv")
            };

            _item = new DownloadClientItem();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.RequireCaptions).Returns(true);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionLanguage).Returns("en");
            Mocker.GetMock<IConfigService>().SetupGet(s => s.CaptionMatchMode).Returns(CaptionMatchMode.RejectUnmatched);
        }

        private void WithNames(params string[] names)
        {
            Mocker.GetMock<ICaptionAvailabilityService>()
                  .Setup(s => s.GetCaptionNames(603, "en"))
                  .Returns(new HashSet<string>(names));
        }

        [Test]
        public void should_accept_matching_file_name()
        {
            WithNames("the matrix 1999 1080p bluray x264 group");
            Subject.IsSatisfiedBy(_localMovie, _item).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_mismatched_file_name()
        {
            WithNames("the matrix 1999 720p webrip x264 other");

            var result = Subject.IsSatisfiedBy(_localMovie, _item);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.CaptionNameMismatch);
        }

        [Test]
        public void should_accept_manual_import()
        {
            WithNames("other name");
            Subject.IsSatisfiedBy(_localMovie, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_existing_file()
        {
            WithNames("other name");
            _localMovie.ExistingFile = true;
            Subject.IsSatisfiedBy(_localMovie, _item).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_movie_has_no_captions()
        {
            WithNames();
            Subject.IsSatisfiedBy(_localMovie, _item).Accepted.Should().BeTrue();
        }
    }
}
