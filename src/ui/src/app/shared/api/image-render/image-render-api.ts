import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CONFIG } from '@app/shared/config/config-token';

@Injectable({ providedIn: 'root' })
export class ImageRenderApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CONFIG);

  renderPreview(template: string): Observable<Blob> {
    return this.http.post(
      `${this.config.apiBaseUrl}/renders/preview`,
      { template },
      {
        responseType: 'blob',
      },
    );
  }
}
