import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { RenderPreviewRequest } from './models/render-preview-request';

const MAX_PREVIEW_MARKUP_LENGTH = 2_048;
export const MAX_PREVIEW_BODY_BYTES = 2_048;

export function canRequestPreview(markup: string): boolean {
  return (
    !!markup.trim() &&
    markup.length <= MAX_PREVIEW_MARKUP_LENGTH &&
    new TextEncoder().encode(JSON.stringify(buildPreviewRequest(markup))).byteLength <=
      MAX_PREVIEW_BODY_BYTES
  );
}

function buildPreviewRequest(markup: string): RenderPreviewRequest {
  return { template: markup };
}

@Injectable({ providedIn: 'root' })
export class PreviewApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RUNTIME_CONFIG);

  renderPreview(markup: string): Observable<Blob> {
    return this.http.post(
      `${this.config.apiBaseUrl}/renders/preview`,
      buildPreviewRequest(markup),
      {
        responseType: 'blob',
      },
    );
  }
}
