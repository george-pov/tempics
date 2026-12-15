import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { AuthSession } from './auth-session';
import { bearerInterceptor } from './bearer-interceptor';

describe('bearerInterceptor', () => {
  const apiBaseUrl = 'https://api.example.test/prefix/api';
  let acquireApiToken: ReturnType<typeof vi.fn>;
  let http: HttpTestingController;

  beforeEach(() => {
    acquireApiToken = vi.fn().mockResolvedValue('fixture-access-token');
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([bearerInterceptor])),
        provideHttpClientTesting(),
        {
          provide: RUNTIME_CONFIG,
          useValue: { ...CONFIG_FIXTURE, apiBaseUrl },
        },
        { provide: AuthSession, useValue: { acquireApiToken } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('adds the acquired bearer token to an API request', async () => {
    const result = firstValueFrom(TestBed.inject(HttpClient).get(`${apiBaseUrl}/templates`));
    await Promise.resolve();
    const request = http.expectOne(`${apiBaseUrl}/templates`);
    expect(request.request.headers.get('Authorization')).toBe('Bearer fixture-access-token');
    request.flush({});
    await result;
  });

  it.each([
    'https://api.example.test.evil.test/prefix/api/templates',
    'https://api.example.test:444/prefix/api/templates',
    'http://api.example.test/prefix/api/templates',
    'https://api.example.test/prefix/api-extra',
    'https://api.example.test/elsewhere',
    'https://api.example.test/prefix/api/../../elsewhere',
    '/config.json',
  ])('does not send a token to %s', (url) => {
    TestBed.inject(HttpClient).get(url).subscribe();
    const request = http.expectOne(url);
    expect(request.request.headers.has('Authorization')).toBe(false);
    expect(acquireApiToken).not.toHaveBeenCalled();
    request.flush({});
  });

  it('does not send the API request when token acquisition fails', async () => {
    acquireApiToken.mockRejectedValue(new Error('sign-in required'));
    await expect(
      firstValueFrom(TestBed.inject(HttpClient).get(`${apiBaseUrl}/templates`)),
    ).rejects.toThrow('sign-in required');
    http.expectNone(() => true);
  });
});
