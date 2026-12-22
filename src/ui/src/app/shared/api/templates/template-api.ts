import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { CreateParameterRequest } from './models/create-parameter-request';
import type { ParameterListResponse } from './models/parameter-list-response';
import type { SaveTemplateRequest } from './models/save-template-request';
import type { TemplateDetail } from './models/template-detail';
import type { TemplateListResponse } from './models/template-list-response';
import type { TemplateParameter } from './models/template-parameter';
import type { TemplateSummary } from './models/template-summary';
import type { UpdateParameterRequest } from './models/update-parameter-request';

function buildSaveRequest({ name, template }: SaveTemplateRequest): SaveTemplateRequest {
  return { name, template };
}

@Injectable({ providedIn: 'root' })
export class TemplateApi {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RUNTIME_CONFIG);

  getTemplates(): Observable<TemplateListResponse> {
    return this.http.get<TemplateListResponse>(`${this.config.apiBaseUrl}/templates`);
  }

  getTemplate(id: string): Observable<TemplateDetail> {
    return this.http.get<TemplateDetail>(
      `${this.config.apiBaseUrl}/templates/${encodeURIComponent(id)}`,
    );
  }

  getParameters(templateId: string): Observable<ParameterListResponse> {
    return this.http.get<ParameterListResponse>(this.parametersUrl(templateId));
  }

  createParameter(
    templateId: string,
    request: CreateParameterRequest,
  ): Observable<TemplateParameter> {
    return this.http.post<TemplateParameter>(this.parametersUrl(templateId), request);
  }

  updateParameter(
    templateId: string,
    parameterName: string,
    request: UpdateParameterRequest,
  ): Observable<TemplateParameter> {
    return this.http.put<TemplateParameter>(this.parameterUrl(templateId, parameterName), request);
  }

  deleteParameter(templateId: string, parameterName: string): Observable<void> {
    return this.http.delete<void>(this.parameterUrl(templateId, parameterName));
  }

  createTemplate(request: SaveTemplateRequest): Observable<TemplateSummary> {
    return this.http.post<TemplateSummary>(
      `${this.config.apiBaseUrl}/templates`,
      buildSaveRequest(request),
    );
  }

  updateTemplate(id: string, request: SaveTemplateRequest): Observable<void> {
    return this.http.put<void>(
      `${this.config.apiBaseUrl}/templates/${encodeURIComponent(id)}`,
      buildSaveRequest(request),
    );
  }

  deleteTemplate(id: string): Observable<void> {
    return this.http
      .delete(`${this.config.apiBaseUrl}/templates/${encodeURIComponent(id)}`, {
        responseType: 'text',
      })
      .pipe(map(() => undefined));
  }

  private parametersUrl(templateId: string): string {
    return `${this.config.apiBaseUrl}/templates/${encodeURIComponent(templateId)}/parameters`;
  }

  private parameterUrl(templateId: string, parameterName: string): string {
    return `${this.parametersUrl(templateId)}/${encodeURIComponent(parameterName)}`;
  }
}
