import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Snackbar } from './snackbar';
import type { SnackbarOptions } from './snackbar-options';

@Injectable({ providedIn: 'root' })
export class SnackbarService {
  private readonly snackbar = inject(MatSnackBar);

  openInfo(message: string): void {
    this.open({ message, kind: 'info', duration: 5000 });
  }

  openWarning(message: string): void {
    this.open({ message, kind: 'warning' });
  }

  openError(message: string): void {
    this.open({ message, kind: 'error' });
  }

  open(options: SnackbarOptions): void {
    this.snackbar.openFromComponent(Snackbar, {
      data: options,
      panelClass: `app-snackbar-${options.kind ?? 'info'}`,
      duration: options.duration ?? 0,
    });
  }
}
