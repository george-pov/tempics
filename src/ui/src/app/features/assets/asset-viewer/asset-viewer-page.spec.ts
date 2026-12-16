import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, type ParamMap } from '@angular/router';
import { BehaviorSubject } from 'rxjs';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { AssetViewerPage } from './asset-viewer-page';

describe('AssetViewerPage', () => {
  const assetsUrl = `${CONFIG_FIXTURE.apiBaseUrl}/assets`;
  const blob = new Blob(['asset'], { type: 'image/webp' });
  let queryParamMap: BehaviorSubject<ParamMap>;
  let fixture: ComponentFixture<AssetViewerPage>;
  let http: HttpTestingController;
  let page: HTMLElement;

  beforeEach(() => {
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = vi.fn(() => 'blob:asset');
        static override revokeObjectURL = vi.fn();
      },
    );
    queryParamMap = new BehaviorSubject(convertToParamMap({ key: 'Logo' }));
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: CONFIG_FIXTURE },
        { provide: ActivatedRoute, useValue: { queryParamMap } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AssetViewerPage);
    page = fixture.nativeElement;
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
    vi.unstubAllGlobals();
    http.verify();
  });

  it('shows progress, displays the response key and releases the preview on exit', () => {
    expect(page.querySelector('[role="progressbar"]')).not.toBeNull();
    http.expectOne(`${assetsUrl}/Logo/content`).flush(blob, {
      headers: { 'X-Asset-Key': 'CompanyLogo' },
    });
    fixture.detectChanges();
    expect(page.querySelector('[role="progressbar"]')).toBeNull();
    expect(page.querySelector('h2')?.textContent).toBe('CompanyLogo');
    expect(page.querySelector('img')?.alt).toBe('CompanyLogo');
    expect(page.querySelector('img')?.src).toBe('blob:asset');
    expect(URL.createObjectURL).toHaveBeenCalledExactlyOnceWith(blob);
    fixture.destroy();
    expect(URL.revokeObjectURL).toHaveBeenCalledExactlyOnceWith('blob:asset');
  });

  it('cancels pending reads and clears the previous image before loading another', () => {
    const pending = http.expectOne(`${assetsUrl}/Logo/content`);
    queryParamMap.next(convertToParamMap({ key: 'Banner' }));
    expect(pending.cancelled).toBe(true);
    http
      .expectOne(`${assetsUrl}/Banner/content`)
      .flush(blob, { headers: { 'X-Asset-Key': 'Banner' } });
    fixture.detectChanges();
    expect(page.querySelector('img')?.alt).toBe('Banner');
    queryParamMap.next(convertToParamMap({ key: 'Photo' }));
    fixture.detectChanges();
    expect(page.querySelector('img')).toBeNull();
    expect(URL.revokeObjectURL).toHaveBeenCalledExactlyOnceWith('blob:asset');
    http.expectOne(`${assetsUrl}/Photo/content`);
  });

  it.each([{}, { key: '  ' }])(
    'skips the request for missing or blank input %j',
    async (params) => {
      http.expectOne(`${assetsUrl}/Logo/content`);
      queryParamMap.next(convertToParamMap(params));
      await fixture.whenStable();
      expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
      expect(page.querySelector('img')).toBeNull();
    },
  );

  it('loads a new key after a failed request', async () => {
    http
      .expectOne(`${assetsUrl}/Logo/content`)
      .flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    expect(page.querySelector('img')).toBeNull();
    queryParamMap.next(convertToParamMap({ key: 'Photo' }));
    http
      .expectOne(`${assetsUrl}/Photo/content`)
      .flush(blob, { headers: { 'X-Asset-Key': 'Photo' } });
    fixture.detectChanges();
    expect(page.querySelector('img')?.alt).toBe('Photo');
  });
});
