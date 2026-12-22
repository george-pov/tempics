import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { getRequestErrorMessage } from '@app/shared/request-error-message';
import { Snackbar } from './snackbar';
import type { SnackbarOptions } from './snackbar-options';

@Injectable({ providedIn: 'root' })
export class SnackbarService {
  private readonly snackbar = inject(MatSnackBar);

  openInfo(message: string): void {
    this.open({ message, messageSeverity: 'info', duration: 5000 });
  }

  openWarning(message: string): void {
    this.open({ message, messageSeverity: 'warning' });
  }

  onRequestError(fallback?: string): (error: unknown) => void {
    return (error) => this.openRequestError(error, fallback);
  }

  openRequestError(error: unknown, fallback?: string): void {
    this.openError(getRequestErrorMessage(error, fallback));
  }

  openError(message: string): void {
    this.open({ message, messageSeverity: 'error' });
  }

  open(options: SnackbarOptions): void {
    this.snackbar.openFromComponent(Snackbar, {
      data: options,
      panelClass: `app-snackbar-${options.messageSeverity ?? 'info'}`,
      duration: options.duration ?? 0,
    });
  }
}
