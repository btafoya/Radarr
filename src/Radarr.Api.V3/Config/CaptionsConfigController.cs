using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using Radarr.Http;
using Radarr.Http.REST.Attributes;

namespace Radarr.Api.V3.Config
{
    [V3ApiController("config/captions")]
    public class CaptionsConfigController : ConfigController<CaptionsConfigResource>
    {
        private const string Mask = "********";

        public CaptionsConfigController(IConfigService configService)
            : base(configService)
        {
        }

        [RestPutById]
        public override Results<Accepted<CaptionsConfigResource>, NotFound> SaveConfig([FromBody] CaptionsConfigResource resource)
        {
            // The key is never sent back in plain text; an unchanged mask keeps the stored key
            if (resource.OpenSubtitlesApiKey == Mask)
            {
                resource.OpenSubtitlesApiKey = _configService.OpenSubtitlesApiKey;
            }

            return base.SaveConfig(resource);
        }

        protected override CaptionsConfigResource ToResource(IConfigService model)
        {
            return new CaptionsConfigResource
            {
                OpenSubtitlesApiKey = model.OpenSubtitlesApiKey.IsNullOrWhiteSpace() ? "" : Mask
            };
        }
    }
}
