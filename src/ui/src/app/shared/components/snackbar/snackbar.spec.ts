import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { SignInCancelled } from '@app/shared/api/sign-in-cancelled';
import { SnackbarService } from './snackbar-service';

describe('Snackbar', () => {
  const closeSelector = 'app-snackbar button[aria-label="Close snackbar"]';

  afterEach(() => TestBed.inject(MatSnackBar).dismiss());

  it('shows the action fallback without exposing request details', () => {
    TestBed.inject(SnackbarService).openRequestError(new Error('private details'), 'Save failed.');
    TestBed.tick();

    const message = document.querySelector('app-snackbar')?.textContent;
    expect(message).toContain('Save failed.');
    expect(message).not.toContain('private details');
  });

  it('shows canceled sign-in instead of an action failure when used as a callback', () => {
    const onError = TestBed.inject(SnackbarService).onRequestError('Delete failed.');
    onError(new SignInCancelled());
    TestBed.tick();

    expect(document.querySelector('app-snackbar')?.textContent).toContain(
      'Sign-in canceled. Try again to continue.',
    );
  });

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
