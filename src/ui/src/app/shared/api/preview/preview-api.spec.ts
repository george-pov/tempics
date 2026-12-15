import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PreviewApi } from './preview-api';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';

describe('PreviewApi', () => {
  const apiBaseUrl = 'https://api.example.test/prefix/api';
  let http: HttpTestingController;
  let api: PreviewApi;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: { ...CONFIG_FIXTURE, apiBaseUrl } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    api = TestBed.inject(PreviewApi);
  });

  afterEach(() => http.verify());

  it('posts the unsaved template to the preview route and returns a PNG blob', () => {
    const receive = vi.fn();
    const png = new Blob(['preview'], { type: 'image/png' });
    api.renderPreview('<Border />').subscribe(receive);
    const request = http.expectOne(`${apiBaseUrl}/renders/preview`);
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(false);
    expect(request.request.headers.has('x-functions-key')).toBe(false);
    expect(request.request.headers.has('Authorization')).toBe(false);
    expect(request.request.body).toEqual({ template: '<Border />' });
    expect(request.request.responseType).toBe('blob');
    request.flush(png);
    expect(receive).toHaveBeenCalledExactlyOnceWith(png);
  });
});
