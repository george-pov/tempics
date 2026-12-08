import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Button } from '@app/shared/components/button/button';
import type { DialogOptions } from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';

@Component({
  selector: 'app-dialog-lab',
  imports: [Button, LabExample, LabPage],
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
  protected readonly warning: DialogOptions = {
    title: 'Delete sample template?',
    message: 'This permanently deletes the sample template.',
    kind: 'warning',
    actions: [
      { id: 'cancel', label: 'Cancel' },
      { id: 'delete', label: 'Delete template', primary: true, variant: 'destructive' },
    ],
  };
  protected readonly error: DialogOptions = {
    title: 'Could not generate image',
    message: 'Try again, pick a different template, or close this dialog.',
    kind: 'error',
    actions: [
      { id: 'close', label: 'Close' },
      { id: 'pick', label: 'Pick a template' },
      { id: 'retry', label: 'Try again', primary: true },
    ],
  };

  protected open(options: DialogOptions): void {
    this.dialog.open(options).pipe(takeUntilDestroyed(this.destroyRef)).subscribe((action) => {
      this.result.set(action === undefined ? 'Dialog dismissed.' : `Selected action: ${action}`);
    });
  }
}
