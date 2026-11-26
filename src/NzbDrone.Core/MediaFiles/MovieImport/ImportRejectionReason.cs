namespace NzbDrone.Core.MediaFiles.MovieImport;

public enum ImportRejectionReason
{
    Unknown,
    FileLocked,
    UnknownMovie,
    DangerousFile,
    ExecutableFile,
    ArchiveFile,
    MovieFolder,
    InvalidFilePath,
    UnsupportedExtension,
    InvalidMovie,
    UnableToParse,
    Error,
    DecisionError,
    MovieAlreadyImported,
    MinimumFreeSpace,
    NoAudio,
    MovieNotFoundInRelease,
    Sample,
    SampleIndeterminate,
    CaptionNameMismatch,
    Unpacking,
    MultiPartMovie,
    NotQualityUpgrade,
    NotRevisionUpgrade,
    NotCustomFormatUpgrade,
    NotCustomFormatUpgradeAfterRename
}
