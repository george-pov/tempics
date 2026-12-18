import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { RenderPreviewRequest } from './models/render-preview-request';

@Injectable({ providedIn: 'root' })
export class PreviewApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RUNTIME_CONFIG);

  renderPreview(markup: string): Observable<Blob> {
    const request: RenderPreviewRequest = { template: markup };
    return this.http.post(`${this.config.apiBaseUrl}/renders/preview`, request, {
      responseType: 'blob',
    });
  }
}
