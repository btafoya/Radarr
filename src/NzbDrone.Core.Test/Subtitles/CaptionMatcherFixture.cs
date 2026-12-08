using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Subtitles;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Subtitles
{
    // Subtitle names taken from OpenSubtitles' English list for Armageddon (1998)
    [TestFixture]
    public class CaptionMatcherFixture : CoreTest
    {
        private static readonly List<OpenSubtitle> Subtitles = new()
        {
            Sub("Armageddon.1998.1080p.BluRay.x265-YAWNTiC_eng"),
            Sub("Armageddon.1998.1080p.BluRay.DTS-HDMA.5.1.AVC.REMUX-FraMeSToR"),
            Sub("Armageddon.1998.iNTERNAL.BDRip.x264-TABULARiA"),
            Sub("Armageddon.1998.Bluray.720p.DTS.2Audio.x264-CHD", "Armageddon.1998.Bluray.720p.DTS.2Audio.x264-CHD"),
            Sub("BluRay.1080p.DTSMA.x264.dxva-SuBoXoNe", "Armageddon.1998.BluRay.1080p.DTSMA.x264.dxva-SuBoXoNe.ENG_HI", hearingImpaired: true),
            Sub("Armageddon (1998)", "Armageddon CD1", "Armageddon CD2")
        };

        private static OpenSubtitle Sub(string release, string file = null, string file2 = null, bool hearingImpaired = false)
        {
            return new OpenSubtitle
            {
                Release = release,
                FileNames = new[] { file, file2 }.Where(f => f != null).ToList(),
                HearingImpaired = hearingImpaired
            };
        }

        [TestCase("Armageddon.1998.1080p.BluRay.x265-YAWNTiC", CaptionMatchType.Exact)]
        [TestCase("Armageddon.1998.iNTERNAL.BDRip.x264-TABULARiA", CaptionMatchType.Exact)]
        [TestCase("armageddon.1998.bluray.720p.dts.2audio.x264-chd", CaptionMatchType.Exact)]
        [TestCase("Armageddon.1998.BluRay.1080p.DTS-HD.MA.5.1.AVC.REMUX-FraMeSToR", CaptionMatchType.Close)]
        [TestCase("Armageddon.1998.Bluray.1080p.Dts.2audio.X264-chd", CaptionMatchType.Group)]
        [TestCase("Armageddon.1998.1080p.BluRay.x264-OFT", CaptionMatchType.None)]
        public void should_match_release_names(string title, CaptionMatchType expected)
        {
            var match = CaptionMatcher.Match(title, Subtitles);

            match.Match.Should().Be(expected);
            match.Available.Should().Be(Subtitles.Count);
        }

        [Test]
        public void should_report_hearing_impaired_match()
        {
            var match = CaptionMatcher.Match("Armageddon.1998.BluRay.1080p.DTSMA.x264.dxva-SuBoXoNe", Subtitles);

            match.Match.Should().Be(CaptionMatchType.Exact);
            match.HearingImpaired.Should().BeTrue();
        }

        [Test]
        public void should_return_none_with_count_when_no_subtitles_match()
        {
            var match = CaptionMatcher.Match("Armageddon.1998.DVDRip.XviD.INTERNAL-ApL", Subtitles);

            match.Match.Should().Be(CaptionMatchType.None);
            match.Subtitle.Should().BeNull();
            match.Available.Should().Be(6);
        }
    }
}
