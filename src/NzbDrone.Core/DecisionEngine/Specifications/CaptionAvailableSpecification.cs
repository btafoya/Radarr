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

            var language = _configService.CaptionLanguage;
            var result = _captions.HasCaptions(subject.Movie.TmdbId, language);

            if (result == false)
            {
                _logger.Debug("No OpenSubtitles captions ({0}) for {1}", language, subject.Movie);

                return DownloadSpecDecision.Reject(DownloadRejectionReason.NoCaptionsAvailable,
                    "No captions ({0}) found in OpenSubtitles for this movie",
                    string.IsNullOrWhiteSpace(language) ? "en" : language);
            }

            return DownloadSpecDecision.Accept();
        }
    }
}
