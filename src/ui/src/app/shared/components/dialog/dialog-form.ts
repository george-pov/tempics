import { inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

export function injectDialogForm<Data, Result = boolean>() {
  const data = inject<Data>(MAT_DIALOG_DATA);
  const ref = inject<MatDialogRef<unknown, Result>>(MatDialogRef);

  return {
    data,
    close: (result?: Result) => ref.close(result),
    setDismissible: (dismissible: boolean) => {
      ref.disableClose = !dismissible;
    },
  };
}
