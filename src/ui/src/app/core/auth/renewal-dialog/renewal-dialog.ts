import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { Button } from '@app/shared/components/button/button';
import { injectDialogForm } from '@app/shared/components/dialog/dialog-form';
import type { RenewalDialogData, RenewalFailure } from './inject-renewal-dialog';

const RENEWAL_ERRORS: Record<RenewalFailure, string> = {
  wrongAccount: 'Sign in with the same account you used to open this page.',
  popupBlocked: 'Allow pop-ups for this site and try again.',
  failed: COMMON_MESSAGES.signInError,
};

@Component({
  selector: 'app-renewal-dialog',
  imports: [Button],
  templateUrl: './renewal-dialog.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RenewalDialog {
  protected readonly dialog = injectDialogForm<RenewalDialogData>();
  protected readonly isSigningIn = signal(false);
  protected readonly error = signal('');

  protected cancel(): void {
    if (!this.isSigningIn()) this.dialog.close();
  }

  protected async signIn(): Promise<void> {
    if (this.isSigningIn()) return;
    this.setSigningIn(true);
    this.error.set('');
    const status = await this.dialog.data.signIn();
    if (status === 'success') {
      this.dialog.close(true);
      return;
    }
    this.setSigningIn(false);
    this.error.set(RENEWAL_ERRORS[status]);
  }

  private setSigningIn(pending: boolean): void {
    this.isSigningIn.set(pending);
    this.dialog.setDismissible(!pending);
  }
}
