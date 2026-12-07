import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, type Observable } from 'rxjs';
import { CONFIG } from '../../config/config-token';
import type { ImageListResponse } from './image-list-response';
import type { ImageContent } from './image-content';

@Injectable({ providedIn: 'root' })
export class ImageApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CONFIG);

  listImages(): Observable<ImageListResponse> {
    return this.http.get<ImageListResponse>(`${this.config.apiBaseUrl}/images`);
  }

  getImage(id: string): Observable<ImageContent> {
    return this.http
      .get(`${this.config.apiBaseUrl}/images/${encodeURIComponent(id)}/content`, {
        observe: 'response',
        responseType: 'blob',
      })
      .pipe(
        map(({ body, headers }) => {
          if (!body?.size || body.type !== 'image/png') {
            throw new Error('Missing PNG response.');
          }

          const disposition = headers.get('Content-Disposition');
          const filename = /filename\*=UTF-8''([^;]+)/i.exec(disposition ?? '')?.[1];
          return { blob: body, filename: filename ? decodeURIComponent(filename) : `${id}.png` };
        }),
      );
  }

  createImage(templateId: string): Observable<void> {
    return this.http
      .post(`${this.config.apiBaseUrl}/images`, { templateId }, { observe: 'response' })
      .pipe(
        map(({ status }) => {
          if (status !== 201) {
            throw new Error('Image creation was not confirmed.');
          }
        }),
      );
  }
}
