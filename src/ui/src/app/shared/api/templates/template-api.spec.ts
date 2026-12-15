import { type HttpRequest, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { TemplateApi } from './template-api';
import type { TemplateDetail } from './models/template-detail';
import type { TemplateListResponse } from './models/template-list-response';
import type { TemplateSummary } from './models/template-summary';

describe('TemplateApi', () => {
  const apiBaseUrl = 'https://api.example.test/prefix/api';
  let http: HttpTestingController;
  let api: TemplateApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { ...CONFIG_FIXTURE, apiBaseUrl } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    api = TestBed.inject(TemplateApi);
  });

  afterEach(() => http.verify());

  function expectNoCredentials(request: HttpRequest<unknown>) {
    expect(request.withCredentials).toBe(false);
    expect(request.headers.has('x-functions-key')).toBe(false);
    expect(request.headers.has('Authorization')).toBe(false);
  }

  it('gets every list item in API order from the configured path', () => {
    const receive = vi.fn();
    api.getTemplates().subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/templates`);
    expectNoCredentials(request.request);
    expect(request.request.method).toBe('GET');

    const response: TemplateListResponse = {
      items: [
        { id: '11111111-1111-1111-1111-111111111111', name: 'Shared name' },
        { id: '22222222-2222-2222-2222-222222222222', name: 'Other name' },
        { id: '33333333-3333-3333-3333-333333333333', name: 'Shared name' },
      ],
    };
    request.flush(response);
    expect(receive).toHaveBeenCalledExactlyOnceWith(response);
  });

  it('posts only the name and template and returns the created summary', () => {
    const receive = vi.fn();
    const draft = {
      id: null,
      name: 'Event invitation',
      template: '<Border>  exact text  </Border>',
    };
    api.createTemplate(draft).subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/templates`);
    expectNoCredentials(request.request);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ name: draft.name, template: draft.template });

    const response: TemplateSummary = {
      id: '11111111-1111-1111-1111-111111111111',
      name: 'Event invitation',
    };
    request.flush(response);
    expect(receive).toHaveBeenCalledExactlyOnceWith(response);
  });

  it('gets one detail from the configured URL with the ID encoded as one segment', () => {
    const receive = vi.fn();
    const id = '11111111-1111-1111-1111-111111111111/?name=other#fragment';
    api.getTemplate(id).subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/templates/${encodeURIComponent(id)}`);
    expectNoCredentials(request.request);
    expect(request.request.method).toBe('GET');
    expect(request.request.body).toBeNull();

    const detail: TemplateDetail = {
      id,
      name: 'Event invitation',
      template: '<Border>  exact text  </Border>\n',
    };
    request.flush(detail);
    expect(receive).toHaveBeenCalledExactlyOnceWith(detail);
  });

  it('puts both fields to one encoded ID and accepts a bodyless success', () => {
    const receive = vi.fn();
    const id = '11111111-1111-1111-1111-111111111111/?name=other#fragment';
    const detail: TemplateDetail = {
      id,
      name: 'Event invitation',
      template: '<Border>  exact text  </Border>\n',
    };
    api.updateTemplate(id, detail).subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/templates/${encodeURIComponent(id)}`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ name: detail.name, template: detail.template });
    expectNoCredentials(request.request);
    expect(request.request.headers.has('If-Match')).toBe(false);
    request.flush(null, { status: 204, statusText: 'No Content' });
    expect(receive).toHaveBeenCalledOnce();
  });

  it('deletes one encoded ID without a body and maps a text response to void', () => {
    const receive = vi.fn();
    const id = '11111111-1111-1111-1111-111111111111/?name=other#fragment';
    api.deleteTemplate(id).subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/templates/${encodeURIComponent(id)}`);
    expect(request.request.method).toBe('DELETE');
    expect(request.request.body).toBeNull();
    expectNoCredentials(request.request);
    expect(request.request.responseType).toBe('text');
    request.flush('deleted');
    expect(receive).toHaveBeenCalledExactlyOnceWith(undefined);
  });
});
