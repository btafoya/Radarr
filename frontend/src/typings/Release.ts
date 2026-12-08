import type DownloadProtocol from 'DownloadClient/DownloadProtocol';
import Language from 'Language/Language';
import { QualityModel } from 'Quality/Quality';
import CustomFormat from 'typings/CustomFormat';

interface Release {
  guid: string;
  protocol: DownloadProtocol;
  age: number;
  ageHours: number;
  ageMinutes: number;
  publishDate: string;
  title: string;
  infoUrl: string;
  indexerId: number;
  indexer: string;
  size: number;
  seeders?: number;
  leechers?: number;
  quality: QualityModel;
  languages: Language[];
  customFormats: CustomFormat[];
  customFormatScore: number;
  mappedMovieId?: number;
  indexerFlags: string[];
  rejections: string[];
  history?: ReleaseHistory;
  captions?: ReleaseCaptions;
  movieRequested: boolean;
  downloadAllowed: boolean;

  isGrabbing?: boolean;
  isGrabbed?: boolean;
  grabError?: string;
}

export interface ReleaseCaptions {
  match: 'exact' | 'close' | 'group' | 'none';
  subtitle?: string;
  hearingImpaired: boolean;
  downloadCount: number;
  available: number;
}

export interface ReleaseHistory {
  grabbed: string;
  failed: string;
}

export default Release;
