import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import {
  MAT_SNACK_BAR_DATA,
  MatSnackBarActions,
  MatSnackBarLabel,
  MatSnackBarRef,
} from '@angular/material/snack-bar';
import { Icon } from '@app/shared/components/icon/icon';
import type { SnackbarOptions } from './snackbar-options';

@Component({
  selector: 'app-snackbar',
  imports: [Icon, MatIconButton, MatSnackBarActions, MatSnackBarLabel],
  templateUrl: './snackbar.html',
  styleUrl: './snackbar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Snackbar {
  private readonly document = inject(DOCUMENT);
  private readonly opener = this.document.activeElement;
  private readonly snackbarRef = inject<MatSnackBarRef<Snackbar>>(MatSnackBarRef);

  protected readonly options = inject<SnackbarOptions>(MAT_SNACK_BAR_DATA);
  protected readonly autoDismiss = (this.options.duration ?? 0) > 0;

  protected close(event: MouseEvent): void {
    if (
      this.document.activeElement === event.currentTarget &&
      this.opener instanceof HTMLElement &&
      this.opener.isConnected
    ) {
      this.opener.focus();
    }
    this.snackbarRef.dismiss();
  }
}
