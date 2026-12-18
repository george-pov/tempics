import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, type Observable } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { AssetContent } from './models/asset-content';
import type { AssetListResponse } from './models/asset-list-response';
import type { AssetSummary } from './models/asset-summary';

@Injectable({ providedIn: 'root' })
export class AssetApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RUNTIME_CONFIG);

  getAssets(): Observable<AssetListResponse> {
    return this.http.get<AssetListResponse>(`${this.config.apiBaseUrl}/assets`);
  }

  getAssetContent(key: string): Observable<AssetContent> {
    return this.http
      .get(`${this.config.apiBaseUrl}/assets/${encodeURIComponent(key)}/content`, {
        observe: 'response',
        responseType: 'blob',
      })
      .pipe(
        map(({ body, headers }) => {
          const assetKey = headers.get('X-Asset-Key');
          if (!assetKey || !body?.size) throw new Error('Missing asset content.');
          return { key: assetKey, blob: body };
        }),
      );
  }

  createAsset(key: string, file: File): Observable<AssetSummary> {
    const body = new FormData();
    body.append('key', key);
    body.append('file', file);
    return this.http.post<AssetSummary>(`${this.config.apiBaseUrl}/assets`, body);
  }

  deleteAsset(key: string): Observable<void> {
    return this.http.delete<void>(`${this.config.apiBaseUrl}/assets/${encodeURIComponent(key)}`);
  }
}
