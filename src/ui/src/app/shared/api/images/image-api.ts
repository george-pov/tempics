import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import type { Observable } from 'rxjs';
import { CONFIG } from '../../config/config-token';
import type { ImageListResponse } from './image-list-response';

@Injectable({ providedIn: 'root' })
export class ImageApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(CONFIG);

  listImages(): Observable<ImageListResponse> {
    return this.http.get<ImageListResponse>(`${this.config.apiBaseUrl}/images`);
  }
}
