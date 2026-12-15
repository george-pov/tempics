import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import { Button } from '@app/shared/components/button/button';
import { Icon } from '@app/shared/components/icon/icon';
import type { DialogData } from './dialog-data';

@Component({
  selector: 'app-dialog',
  imports: [Button, Icon, MatDialogTitle, MatDialogContent, MatDialogActions],
  templateUrl: './dialog.html',
  styleUrl: './dialog.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Dialog {
  protected readonly data = inject<DialogData>(MAT_DIALOG_DATA);
  private readonly dialogRef = inject<MatDialogRef<Dialog, string>>(MatDialogRef);
  protected readonly messageSeverity = this.data.options.messageSeverity ?? 'info';

  protected select(id: string): void {
    this.dialogRef.close(id);
  }
}
