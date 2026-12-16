import type { AssetSummary } from './asset-summary';

export interface AssetListResponse {
  readonly items: readonly AssetSummary[];
}
