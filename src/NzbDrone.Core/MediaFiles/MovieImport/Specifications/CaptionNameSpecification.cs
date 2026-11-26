using System.IO;
using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Subtitles;

namespace NzbDrone.Core.MediaFiles.MovieImport.Specifications
{
    // Verifies the actual downloaded file name against OpenSubtitles. Only flags tracked
    // downloads; manual imports and existing files are never blocked.
    public class CaptionNameSpecification : IImportDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICaptionAvailabilityService _captions;
        private readonly Logger _logger;

        public CaptionNameSpecification(IConfigService configService,
                                        ICaptionAvailabilityService captions,
                                        Logger logger)
        {
            _configService = configService;
            _captions = captions;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalMovie localMovie, DownloadClientItem downloadClientItem)
        {
            if (!_configService.RequireCaptions ||
                _configService.CaptionMatchMode != CaptionMatchMode.RejectUnmatched ||
                localMovie.ExistingFile ||
                downloadClientItem == null ||
                localMovie.Movie == null)
            {
                return ImportSpecDecision.Accept();
            }

            var language = string.IsNullOrWhiteSpace(_configService.CaptionLanguage) ? "en" : _configService.CaptionLanguage;
            var names = _captions.GetCaptionNames(localMovie.Movie.TmdbId, language);

            // Unknown or movie has none (grabbed before the setting was enabled): don't block import
            if (names == null || names.Count == 0)
            {
                return ImportSpecDecision.Accept();
            }

            var fileName = CaptionNameNormalizer.Normalize(Path.GetFileName(localMovie.Path));

            if (names.Contains(fileName))
            {
                return ImportSpecDecision.Accept();
            }

            _logger.Debug("File name '{0}' has no matching OpenSubtitles caption", localMovie.Path);

            return ImportSpecDecision.Reject(ImportRejectionReason.CaptionNameMismatch,
                "No caption in OpenSubtitles matches file name");
        }
    }
}
