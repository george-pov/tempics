import { TestBed } from '@angular/core/testing';
import { CopyableCode } from './copyable-code';

describe('CopyableCode', () => {
  const code = '{DynamicResource Asset_CompanyLogo}';

  afterEach(() => vi.unstubAllGlobals());

  async function clickCopy(writeText: Clipboard['writeText']) {
    vi.stubGlobal('navigator', { clipboard: { writeText } });
    const fixture = TestBed.createComponent(CopyableCode);
    fixture.componentRef.setInput('code', code);
    await fixture.whenStable();
    const host: HTMLElement = fixture.nativeElement;
    const button = host.querySelector<HTMLButtonElement>(`button[aria-label="Copy ${code}"]`)!;
    button.click();
    await fixture.whenStable();
    return host;
  }

  it('copies the displayed code and confirms success', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    const host = await clickCopy(writeText);
    expect(host.querySelector('code')?.textContent).toBe(code);
    expect(writeText).toHaveBeenCalledExactlyOnceWith(code);
    expect(document.querySelector('app-snackbar')?.textContent).toContain('Copied');
  });

  it('keeps the code available for manual copying if clipboard access fails', async () => {
    const host = await clickCopy(vi.fn().mockRejectedValue(new Error('Access denied')));
    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Copy failed. Select the code and copy it manually.',
    );
    expect(host.querySelector('code')?.textContent).toBe(code);
  });
});
