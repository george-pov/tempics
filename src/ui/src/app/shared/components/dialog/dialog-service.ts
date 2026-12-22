import { DOCUMENT } from '@angular/common';
import { inject, Injectable, type Type } from '@angular/core';
import { MatDialog, type MatDialogConfig } from '@angular/material/dialog';
import { NavigationStart, Router } from '@angular/router';
import { filter, map, Observable, takeUntil } from 'rxjs';
import { Dialog } from './dialog';
import type { DialogData } from './dialog-data';
import type { DialogOptions } from './dialog-options';

let dialogIdCounter = 0;

@Injectable({ providedIn: 'root' })
export class DialogService {
  private readonly dialog = inject(MatDialog);
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);

  open<Id extends string>(options: DialogOptions<Id>): Observable<Id | undefined> {
    const id = `app-dialog-${++dialogIdCounter}`;
    const titleId = `${id}-title`;
    const messageId = `${id}-message`;
    const data: DialogData = { options, titleId, messageId };
    const hasSafeAction = options.actions.some((action) => action.intent !== 'destructive');
    return this.openModal<Dialog, DialogData, Id>(Dialog, {
      data,
      ariaLabelledBy: titleId,
      ariaDescribedBy: messageId,
      autoFocus: hasSafeAction ? '.is-safe button' : 'first-heading',
    });
  }

  openForm<Data extends { readonly title: string }, Result = boolean>(
    component: Type<unknown>,
    data: Data,
    initialFocus: string,
  ): Observable<Result | undefined> {
    return this.openModal<unknown, Data, Result>(component, {
      data,
      ariaLabel: data.title,
      autoFocus: initialFocus,
    });
  }

  private openModal<Content, Data, Result>(
    component: Type<Content>,
    config: MatDialogConfig<Data>,
  ): Observable<Result | undefined> {
    const invoker = this.document.activeElement;
    const dialogRef = this.dialog.open<Content, Data, Result>(component, {
      restoreFocus: false,
      closeOnNavigation: true,
      width: '28rem',
      maxWidth: 'calc(100vw - 2rem)',
      enterAnimationDuration: 0,
      exitAnimationDuration: 0,
      ...config,
    });

    let isNavigating = false;
    const closed = dialogRef.afterClosed();
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationStart),
        takeUntil(closed),
      )
      .subscribe(() => {
        isNavigating = true;
        dialogRef.close();
      });

    closed.subscribe(() => {
      if (!isNavigating && invoker instanceof HTMLElement && invoker.isConnected) {
        invoker.focus();
      }
    });

    return closed.pipe(map((result) => (isNavigating ? undefined : result)));
  }
}
