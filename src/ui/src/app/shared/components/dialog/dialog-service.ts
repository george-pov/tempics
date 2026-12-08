import { DOCUMENT } from '@angular/common';
import { inject, Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { NavigationStart, Router } from '@angular/router';
import { filter, map, Observable, takeUntil } from 'rxjs';
import { Dialog } from './dialog';
import type { DialogData } from './dialog-data';
import type { DialogOptions } from './dialog-options';

let nextDialogId = 0;

@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly dialog = inject(MatDialog);
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);

  open<Id extends string>(options: DialogOptions<Id>): Observable<Id | undefined> {
    const invoker = this.document.activeElement;
    const id = `app-dialog-${++nextDialogId}`;
    const titleId = `${id}-title`;
    const messageId = `${id}-message`;
    const data: DialogData = { options, titleId, messageId };
    const hasSafeAction = options.actions.some((action) => action.variant !== 'destructive');
    const dialogRef = this.dialog.open<Dialog, DialogData, Id>(Dialog, {
      data,
      ariaLabelledBy: titleId,
      ariaDescribedBy: messageId,
      autoFocus: hasSafeAction ? '.safe-action button' : 'first-heading',
      restoreFocus: false,
      closeOnNavigation: true,
      width: '28rem',
      maxWidth: 'calc(100vw - 2rem)',
      enterAnimationDuration: 0,
      exitAnimationDuration: 0,
    });

    let navigating = false;
    const closed = dialogRef.afterClosed();
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationStart),
        takeUntil(closed),
      )
      .subscribe(() => {
        navigating = true;
        dialogRef.close();
      });

    closed.subscribe(() => {
      if (!navigating && invoker instanceof HTMLElement && invoker.isConnected) {
        invoker.focus();
      }
    });

    return closed.pipe(map((result) => (navigating ? undefined : result)));
  }
}
