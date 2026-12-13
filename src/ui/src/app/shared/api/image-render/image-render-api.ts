import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CONFIG } from '@app/shared/config/config-token';

const MAX_PREVIEW_MARKUP_LENGTH = 2_048;
const MAX_PREVIEW_BODY_BYTES = 2_048;

export function canRequestPreview(template: string): boolean {
  return (
    !!template.trim() &&
    template.length <= MAX_PREVIEW_MARKUP_LENGTH &&
    new TextEncoder().encode(JSON.stringify(previewPayload(template))).byteLength <=
      MAX_PREVIEW_BODY_BYTES
  );
}

function previewPayload(template: string) {
  return { template };
}

@Injectable({ providedIn: 'root' })
export class ImageRenderApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CONFIG);

  renderPreview(template: string): Observable<Blob> {
    return this.http.post(`${this.config.apiBaseUrl}/renders/preview`, previewPayload(template), {
      responseType: 'blob',
    });
  }
}
