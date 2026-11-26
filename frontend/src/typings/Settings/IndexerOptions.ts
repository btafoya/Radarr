export default interface IndexerOptions {
  minimumAge: number;
  retention: number;
  maximumSize: number;
  rssSyncInterval: number;
  preferIndexerFlags: boolean;
  availabilityDelay: number;
  whitelistedHardcodedSubs: string[];
  allowHardcodedSubs: boolean;
  requireCaptions: boolean;
  captionLanguage: string;
  captionMatchMode: string;
  openSubtitlesApiKey: string;
}
