import type { ImageSummary } from './image-summary';

export interface ImageListResponse {
  readonly items: readonly ImageSummary[];
}
