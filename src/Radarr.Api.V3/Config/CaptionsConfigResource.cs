using Radarr.Http.REST;

namespace Radarr.Api.V3.Config
{
    public class CaptionsConfigResource : RestResource
    {
        public string OpenSubtitlesApiKey { get; set; }
    }
}
