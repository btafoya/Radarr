namespace NzbDrone.Core.Configuration
{
    public enum CaptionMatchMode
    {
        // Reject releases whose name has no matching caption (default)
        RejectUnmatched,

        // Accept if the movie has any captions; name match is not required
        MovieLevel
    }
}
