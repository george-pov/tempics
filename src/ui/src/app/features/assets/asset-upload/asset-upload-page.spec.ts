import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { AssetUploadPage } from './asset-upload-page';

describe('AssetUploadPage', () => {
  const revoke = vi.fn();

  beforeEach(() => {
    revoke.mockClear();
    vi.stubGlobal(
      'URL',
      class extends URL {
        static override createObjectURL(file: Blob | MediaSource): string {
          return file instanceof File ? 'blob:' + file.name : 'blob:preview';
        }

        static override revokeObjectURL = revoke;
      },
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AssetApi, useValue: {} }],
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  it('shows the naming rules in the asset key tooltip', async () => {
    const fixture = TestBed.createComponent(AssetUploadPage);
    await fixture.whenStable();
    const page: HTMLElement = fixture.nativeElement;
    const help = page.querySelector('button[aria-label="Key help"]')!;
    const rules = document.getElementById(help.getAttribute('aria-describedby')!)?.textContent;
    expect(rules).toContain('Start with a letter.');
    expect(rules).toContain('Max 64 characters.');
    expect(page.textContent).not.toContain('Start with a letter.');
    expect(page.textContent).toContain('0 / 64');
  });

  it('shows image requirements in the file picker tooltip', async () => {
    const fixture = TestBed.createComponent(AssetUploadPage);
    await fixture.whenStable();
    const page: HTMLElement = fixture.nativeElement;
    const help = page.querySelector('button[aria-label="Image help"]')!;
    const requirements = document.getElementById(help.getAttribute('aria-describedby')!);
    expect(requirements?.textContent).toBe(
      'Choose a PNG, JPEG, WebP or BMP up to 5 MiB and 2048 x 2048 pixels.',
    );
    expect(page.textContent).not.toContain('Choose a PNG');
  });

  it('enables Cancel for changes and Save for a valid key and image', () => {
    const fixture = TestBed.createComponent(AssetUploadPage);
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    const key = page.querySelector<HTMLInputElement>('input[type="text"]')!;
    const picker = page.querySelector<HTMLInputElement>('input[type="file"]')!;
    const cancel = page.querySelector<HTMLButtonElement>('button[type="reset"]')!;
    const save = page.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    function enterKey(value: string) {
      key.value = value;
      key.dispatchEvent(new Event('input'));
      fixture.detectChanges();
    }

    expect(cancel.disabled).toBe(true);
    expect(save.disabled).toBe(true);
    enterKey('Logo');
    expect(cancel.disabled).toBe(false);
    expect(save.disabled).toBe(true);
    enterKey('');
    expect(cancel.disabled).toBe(true);

    Object.defineProperty(picker, 'files', { value: [new File([], 'logo.jpg')] });
    picker.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(page.querySelector('img')).not.toBeNull();
    expect(cancel.disabled).toBe(false);
    expect(save.disabled).toBe(true);
    enterKey('   ');
    expect(save.disabled).toBe(true);
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('required');
    for (const invalid of ['1Logo', '_Logo', 'Logo 1', 'Logo-1', '\u00c9clair']) {
      enterKey(invalid);
      expect(save.disabled).toBe(true);
      expect(key.getAttribute('aria-invalid')).toBe('true');
      expect(page.querySelector('[role="alert"]')?.textContent).toContain('Start with a letter.');
    }
    enterKey('A'.repeat(65));
    expect(save.disabled).toBe(true);
    expect(page.querySelector('[role="alert"]')?.textContent).toContain('Max 64 characters.');
    const valid = 'Logo_2'.padEnd(64, 'a');
    enterKey(`  ${valid}  `);
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(save.disabled).toBe(false);
    key.focus();
    key.blur();
    fixture.detectChanges();
    expect(key.value).toBe(valid);

    cancel.click();
    fixture.detectChanges();
    expect(cancel.disabled).toBe(true);
    expect(save.disabled).toBe(true);
    expect(key.value).toBe('');
    expect(page.querySelector('[role="status"]')?.textContent).toBe('No file chosen');
    expect(page.querySelector('img')).toBeNull();
    expect(revoke).toHaveBeenCalledWith('blob:logo.jpg');
  });

  it('previews the selected file and releases each URL when finished', () => {
    const fixture = TestBed.createComponent(AssetUploadPage);
    fixture.detectChanges();
    const page: HTMLElement = fixture.nativeElement;
    const picker = page.querySelector<HTMLInputElement>('input[type="file"]')!;
    expect(page.querySelector('img')).toBeNull();

    for (const name of ['logo.jpg', 'banner.webp']) {
      Object.defineProperty(picker, 'files', { configurable: true, value: [new File([], name)] });
      picker.dispatchEvent(new Event('change'));
      fixture.detectChanges();
      expect(page.querySelector('[role="status"]')?.textContent).toBe(name);
      expect(page.querySelector('img')?.getAttribute('src')).toBe('blob:' + name);
      expect(page.querySelector('img')?.alt).toBe(name);
    }

    expect(revoke).toHaveBeenCalledWith('blob:logo.jpg');
    fixture.destroy();
    expect(revoke).toHaveBeenCalledWith('blob:banner.webp');
  });
});
