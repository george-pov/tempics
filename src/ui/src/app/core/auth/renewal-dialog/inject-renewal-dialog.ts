import { injectAsync } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export type RenewalFailure = 'wrongAccount' | 'popupBlocked' | 'failed';

export interface RenewalDialogData {
  readonly title: string;
  readonly signIn: () => Promise<'success' | RenewalFailure>;
}

export function injectRenewalDialog() {
  const getDialog = injectAsync(() =>
    import('@app/shared/components/dialog/dialog-service').then((m) => m.DialogService),
  );

  return async (signIn: RenewalDialogData['signIn']) => {
    const [dialog, { RenewalDialog }] = await Promise.all([
      getDialog(),
      import('./renewal-dialog'),
    ]);
    return firstValueFrom(
      dialog.openForm<RenewalDialogData>(
        RenewalDialog,
        { title: 'Sign in again', signIn },
        '.sign-in button',
      ),
    );
  };
}
