import { inject } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';

export function injectDialogForm<Data>() {
  const data = inject<Data>(MAT_DIALOG_DATA);
  const ref = inject<MatDialogRef<unknown, boolean>>(MatDialogRef);

  return {
    data,
    close: (saved?: boolean) => ref.close(saved),
    setDismissible: (dismissible: boolean) => {
      ref.disableClose = !dismissible;
    },
  };
}
