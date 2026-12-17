import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import {
  ActivatedRoute,
  convertToParamMap,
  provideRouter,
  Router,
  type ParamMap,
} from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ImageViewerPage } from './image-viewer-page';

describe('ImageViewerPage', () => {
  const imagesUrl = `${CONFIG_FIXTURE.apiBaseUrl}/images`;
  const png = new Blob(['preview'], { type: 'image/png' });
  let queryParamMap: BehaviorSubject<ParamMap>;
  let fixture: ComponentFixture<ImageViewerPage>;
  let http: HttpTestingController;
  let page: HTMLElement;

  beforeEach(() => {
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL = vi.fn(() => 'blob:preview');
        static override revokeObjectURL = vi.fn();
      },
    );
    queryParamMap = new BehaviorSubject(convertToParamMap({ id: 'first' }));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: RUNTIME_CONFIG, useValue: CONFIG_FIXTURE },
        { provide: ActivatedRoute, useValue: { queryParamMap } },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ImageViewerPage);
    page = fixture.nativeElement;
    http.expectOne(`${imagesUrl}/first/content`).flush(png, {
      headers: { 'Content-Disposition': "attachment; filename*=UTF-8''Event%20invitation.png" },
    });
    fixture.detectChanges();
  });

  afterEach(() => {
    fixture.destroy();
    vi.unstubAllGlobals();
    http.verify();
  });

  function deleteButton() {
    return Array.from(page.querySelectorAll('button')).find((button) =>
      /^(Delete image|Deleting\.\.\.)$/.test(button.textContent.trim()),
    )!;
  }

  function confirmDelete(id: string) {
    deleteButton().click();
    fixture.detectChanges();
    return http.expectOne({ method: 'DELETE', url: `${imagesUrl}/${id}` });
  }

  it('uses the generated PNG dimensions', () => {
    const image = page.querySelector('img')!;
    expect(image.hasAttribute('width')).toBe(false);
    expect(image.hasAttribute('height')).toBe(false);
  });

  it('releases the displayed preview URL when the viewer closes', () => {
    expect(URL.createObjectURL).toHaveBeenCalledExactlyOnceWith(png);
    expect(page.querySelector('img')?.getAttribute('src')).toBe('blob:preview');
    fixture.destroy();
    expect(URL.revokeObjectURL).toHaveBeenCalledExactlyOnceWith('blob:preview');
  });

  it.each([
    { reason: 'empty', body: new Blob([], { type: 'image/png' }) },
    { reason: 'non-PNG', body: new Blob(['text'], { type: 'text/plain' }) },
  ])('shows a load error when the response is $reason', async ({ body }) => {
    queryParamMap.next(convertToParamMap({ id: 'second' }));
    http.expectOne(`${imagesUrl}/second/content`).flush(body);
    await fixture.whenStable();

    expect(page.querySelector('img')).toBeNull();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Could not load data.');
  });

  it('downloads the displayed image with its decoded filename', () => {
    const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
    try {
      const download = Array.from(page.querySelectorAll('button')).find(
        (button) => button.textContent?.trim() === 'Download image',
      )!;
      download.click();
      expect(click).toHaveBeenCalledOnce();
      const link = click.mock.contexts[0] as HTMLAnchorElement;
      expect(link.href).toBe('blob:preview');
      expect(link.download).toBe('Event invitation.png');
    } finally {
      click.mockRestore();
    }
  });

  it('keeps the selected image when deletion is cancelled', async () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    deleteButton().click();
    await fixture.whenStable();
    const dialog = document.querySelector('[role="dialog"]')!;
    expect(dialog.querySelector('p')?.textContent).toContain('Event invitation.png');
    Array.from(dialog.querySelectorAll('button'))
      .find((button) => button.textContent?.trim() === 'Cancel')!
      .click();
    await vi.waitFor(() => expect(document.querySelector('[role="dialog"]')).toBeNull());
    expect(page.querySelector('img')?.alt).toBe('Event invitation.png');
    expect(navigate).not.toHaveBeenCalled();
    expect(deleteButton().disabled).toBe(false);
    http.expectNone({ method: 'DELETE', url: `${imagesUrl}/first` });
  });

  it('shows a dismissible error and unlocks Delete after a failed request', async () => {
    const confirm = vi
      .spyOn(TestBed.inject(DialogService), 'open')
      .mockReturnValueOnce(of('delete'));
    const request = confirmDelete('first');
    expect(deleteButton().disabled).toBe(true);
    request.flush(null, { status: 500, statusText: 'Internal Server Error' });
    await fixture.whenStable();
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Delete failed.');
    expect(
      document.querySelector('app-snackbar button[aria-label="Close snackbar"]'),
    ).not.toBeNull();
    expect(deleteButton().disabled).toBe(false);
    confirm.mockReturnValueOnce(of('cancel'));
    deleteButton().click();
    expect(confirm).toHaveBeenCalledTimes(2);
    http.expectNone({ method: 'DELETE', url: `${imagesUrl}/first` });
  });

  it.each(['success', 'failure'])(
    'keeps the new image deletion pending after a late delete %s',
    async (outcome) => {
      vi.spyOn(TestBed.inject(DialogService), 'open').mockReturnValue(of('delete'));
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      const first = confirmDelete('first');
      queryParamMap.next(convertToParamMap({ id: 'second' }));
      http.expectOne(`${imagesUrl}/second/content`).flush(png);
      fixture.detectChanges();
      expect(page.querySelector('img')?.alt).toBe('second.png');
      expect(deleteButton().disabled).toBe(false);
      const second = confirmDelete('second');
      expect(deleteButton().disabled).toBe(true);

      if (outcome === 'success') {
        first.flush(null, { status: 204, statusText: 'No Content' });
      } else {
        first.flush(null, { status: 500, statusText: 'Internal Server Error' });
      }
      await fixture.whenStable();
      expect(navigate).not.toHaveBeenCalled();
      expect(document.querySelector('app-snackbar')).toBeNull();
      expect(deleteButton().disabled).toBe(true);

      second.flush(null, { status: 500, statusText: 'Internal Server Error' });
      await fixture.whenStable();
      expect(deleteButton().disabled).toBe(false);
    },
  );
});
