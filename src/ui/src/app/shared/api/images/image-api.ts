import { HttpClient, type HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, type Observable } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { isNonEmptyPng } from '@app/shared/api/image-formats';
import type { CreateImageRequest } from './models/create-image-request';
import type { ImageContent } from './models/image-content';
import type { ImageListResponse } from './models/image-list-response';
import type { ImageSummary } from './models/image-summary';

function readImageContent({ body, headers }: HttpResponse<Blob>, id: string): ImageContent {
  if (!isNonEmptyPng(body)) {
    throw new Error('Missing PNG response.');
  }

  const disposition = headers.get('Content-Disposition') ?? '';
  const filename = /filename\*=UTF-8''([^;]+)/i.exec(disposition)?.[1];
  return { blob: body, filename: filename ? decodeURIComponent(filename) : `${id}.png` };
}

@Injectable({ providedIn: 'root' })
export class ImageApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RUNTIME_CONFIG);

  getImages(): Observable<ImageListResponse> {
    return this.http.get<ImageListResponse>(`${this.config.apiBaseUrl}/images`);
  }

  getImageContent(id: string): Observable<ImageContent> {
    return this.http
      .get(`${this.config.apiBaseUrl}/images/${encodeURIComponent(id)}/content`, {
        observe: 'response',
        responseType: 'blob',
      })
      .pipe(map((response) => readImageContent(response, id)));
  }

  deleteImage(id: string): Observable<void> {
    return this.http.delete<void>(`${this.config.apiBaseUrl}/images/${encodeURIComponent(id)}`);
  }

  createImage(request: CreateImageRequest): Observable<ImageSummary> {
    const body = new FormData();
    body.append('templateId', request.templateId);
    const text: Record<string, string> = {};
    for (const { name, value } of request.values) {
      if (typeof value === 'string') {
        text[name] = value;
      } else {
        body.append(name, value);
      }
    }
    if (Object.keys(text).length) body.append('text', JSON.stringify(text));
    return this.http.post<ImageSummary>(`${this.config.apiBaseUrl}/images`, body);
  }
}
