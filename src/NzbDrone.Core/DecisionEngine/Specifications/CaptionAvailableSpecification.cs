using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Subtitles;

namespace NzbDrone.Core.DecisionEngine.Specifications
{
    public class CaptionAvailableSpecification : IDownloadDecisionEngineSpecification
    {
        private readonly IConfigService _configService;
        private readonly ICaptionAvailabilityService _captions;
        private readonly Logger _logger;

        public CaptionAvailableSpecification(IConfigService configService,
                                             ICaptionAvailabilityService captions,
                                             Logger logger)
        {
            _configService = configService;
            _captions = captions;
            _logger = logger;
        }

        public SpecificationPriority Priority => SpecificationPriority.Database;

        // Captions may be published later, so let a future search re-evaluate.
        public RejectionType Type => RejectionType.Temporary;

        public DownloadSpecDecision IsSatisfiedBy(RemoteMovie subject, ReleaseDecisionInformation information)
        {
            if (!_configService.RequireCaptions || subject.Movie == null)
            {
                return DownloadSpecDecision.Accept();
            }

            var language = string.IsNullOrWhiteSpace(_configService.CaptionLanguage) ? "en" : _configService.CaptionLanguage;
            var names = _captions.GetCaptionNames(subject.Movie.TmdbId, language);

            // Unknown (lookup failed / no API key): fail open
            if (names == null)
            {
                return DownloadSpecDecision.Accept();
            }

            if (names.Count == 0)
            {
                _logger.Debug("No OpenSubtitles captions ({0}) for {1}", language, subject.Movie);

                return DownloadSpecDecision.Reject(DownloadRejectionReason.NoCaptionsAvailable,
                    "No captions ({0}) found in OpenSubtitles for this movie", language);
            }

            if (_configService.CaptionMatchMode == CaptionMatchMode.MovieLevel)
            {
                return DownloadSpecDecision.Accept();
            }

            var releaseTitle = CaptionNameNormalizer.Normalize(subject.Release?.Title);

            if (!names.Contains(releaseTitle))
            {
                _logger.Debug("No OpenSubtitles caption matches release name '{0}'", subject.Release?.Title);

                return DownloadSpecDecision.Reject(DownloadRejectionReason.NoCaptionNameMatch,
                    "No caption in OpenSubtitles matches release name");
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
