import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Button } from '@app/shared/components/button/button';
import {
  deleteDialogOptions,
  type DialogOptions,
} from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-dialog-lab',
  imports: [Button, LabExample, LabSection],
  templateUrl: './dialog-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DialogLab {
  private readonly dialog = inject(DialogService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly result = signal('');
  protected readonly info: DialogOptions = {
    title: 'Image generated',
    message: 'Your image is ready to download.',
    actions: [{ id: 'ok', label: 'OK', primary: true }],
  };
  protected readonly warning = deleteDialogOptions(
    'Delete template',
    'This permanently deletes the sample template.',
    'Delete sample template?',
  );
  protected readonly error: DialogOptions = {
    title: 'Could not generate image',
    message: 'Try again, pick a different template, or close this dialog.',
    messageSeverity: 'error',
    actions: [
      { id: 'close', label: 'Close' },
      { id: 'pick', label: 'Pick a template' },
      { id: 'retry', label: 'Try again', primary: true },
    ],
  };

  protected open(options: DialogOptions): void {
    this.dialog
      .open(options)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((action) => {
        this.result.set(action === undefined ? 'Dialog dismissed.' : `Selected action: ${action}`);
      });
  }
}
