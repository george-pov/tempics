import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SnackbarService } from './snackbar-service';

describe('Snackbar dismissal', () => {
  const closeSelector = 'app-snackbar button[aria-label="Close snackbar"]';

  afterEach(() => TestBed.inject(MatSnackBar).dismiss());

  it.each([undefined, 0])('allows manual dismissal with duration %s', async (duration) => {
    const opener = document.createElement('button');
    document.body.append(opener);
    try {
      opener.focus();
      TestBed.inject(SnackbarService).open({ message: 'Image ready.', duration });
      TestBed.tick();

      const close = document.querySelector<HTMLButtonElement>(closeSelector)!;
      expect(document.activeElement).toBe(opener);
      close.focus();
      close.click();

      expect(document.activeElement).toBe(opener);
      await vi.waitFor(() => expect(document.querySelector('app-snackbar')).toBeNull());
    } finally {
      opener.remove();
    }
  });

  it('automatically dismisses with a positive duration', async () => {
    TestBed.inject(SnackbarService).open({ message: 'Image ready.', duration: 50 });
    TestBed.tick();

    expect(document.querySelector('app-snackbar')?.textContent).toContain('Image ready.');
    expect(document.querySelector(closeSelector)).toBeNull();
    await vi.waitFor(() => expect(document.querySelector('app-snackbar')).toBeNull());
  });
});
