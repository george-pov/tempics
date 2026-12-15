import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import type { FormControl } from '@angular/forms';
import { finalize, type Subscription } from 'rxjs';
import { isNonEmptyPng } from '@app/shared/api/image-formats';
import { canRequestPreview, PreviewApi } from '@app/shared/api/preview/preview-api';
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
    const markup = this.markupControl().value;
    if (!canRequestPreview(markup)) return;

    this.clearPreview();
    this.isRendering.set(true);
    this.previewSubscription = this.previewApi
      .renderPreview(markup)
      .pipe(finalize(() => this.isRendering.set(false)))
      .subscribe({
        next: (blob) => this.showPreview(blob),
        error: () => this.showPreviewError(),
      });
  }

  private showPreview(blob: Blob): void {
    if (!isNonEmptyPng(blob)) {
      this.showPreviewError();
      return;
    }

    try {
      this.previewUrl.set(URL.createObjectURL(blob));
    } catch {
      this.showPreviewError();
    }
  }

  private showPreviewError(): void {
    this.snackbar.openError('Could not preview this markup. Check it and try again.');
  }

  private clearPreview(): void {
    this.previewSubscription?.unsubscribe();
    this.previewSubscription = undefined;

    const url = this.previewUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewUrl.set(null);
  }
}
