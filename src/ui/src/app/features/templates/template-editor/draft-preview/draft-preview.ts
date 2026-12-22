import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import type { FormControl } from '@angular/forms';
import { finalize, type Subscription } from 'rxjs';
import { isNonEmptyPng } from '@app/shared/api/image-formats';
import { PreviewApi } from '@app/shared/api/preview/preview-api';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { COMMON_MESSAGES } from '@app/shared/common-messages';

@Component({
  selector: 'app-draft-preview',
  imports: [ProgressBar],
  templateUrl: './draft-preview.html',
  styleUrl: './draft-preview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DraftPreview {
  readonly markupControl = input.required<FormControl<string>>();
  readonly isRendering = signal(false);
  protected readonly messages = COMMON_MESSAGES;
  protected readonly previewUrl = signal<string | null>(null);
  private readonly previewApi = inject(PreviewApi);
  private readonly snackbar = inject(SnackbarService);
  private readonly previewError = 'Could not preview this markup. Check it and try again.';
  private previewSubscription: Subscription | undefined;

  constructor() {
    effect((onCleanup) => {
      const markupSubscription = this.markupControl().valueChanges.subscribe(() =>
        this.clearPreview(),
      );

      onCleanup(() => {
        markupSubscription.unsubscribe();
        this.clearPreview();
      });
    });
  }

  renderPreview(): void {
    this.clearPreview();
    this.isRendering.set(true);
    this.previewSubscription = this.previewApi
      .renderPreview(this.markupControl().value)
      .pipe(finalize(() => this.isRendering.set(false)))
      .subscribe({
        next: (blob) => this.showPreview(blob),
        error: this.snackbar.onRequestError(this.previewError),
      });
  }

  private showPreview(blob: Blob): void {
    if (!isNonEmptyPng(blob)) {
      this.snackbar.openError(this.previewError);
      return;
    }

    try {
      this.previewUrl.set(URL.createObjectURL(blob));
    } catch {
      this.snackbar.openError(this.previewError);
    }
  }

  private clearPreview(): void {
    this.previewSubscription?.unsubscribe();
    this.previewSubscription = undefined;

    const url = this.previewUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewUrl.set(null);
  }
}
