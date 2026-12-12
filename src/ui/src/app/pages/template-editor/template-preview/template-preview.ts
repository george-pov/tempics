import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
  type OnInit,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import type { FormControl } from '@angular/forms';
import { finalize, type Subscription } from 'rxjs';
import { canRequestPreview, ImageRenderApi } from '@app/shared/api/image-render/image-render-api';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

@Component({
  selector: 'app-template-preview',
  imports: [ProgressBar],
  templateUrl: './template-preview.html',
  styleUrl: './template-preview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplatePreview implements OnInit {
  readonly markup = input.required<FormControl<string>>();
  readonly isPreviewing = signal(false);
  protected readonly previewUrl = signal<string | null>(null);
  private readonly imageRenderApi = inject(ImageRenderApi);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);
  private previewSubscription: Subscription | undefined;

  ngOnInit(): void {
    this.markup()
      .valueChanges.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.clearPreview());
    this.destroyRef.onDestroy(() => this.clearPreview());
  }

  renderPreview(): void {
    const markup = this.markup().value;
    if (!canRequestPreview(markup)) return;

    this.clearPreview();
    this.isPreviewing.set(true);
    this.previewSubscription = this.imageRenderApi
      .renderPreview(markup)
      .pipe(finalize(() => this.isPreviewing.set(false)))
      .subscribe({
        next: (blob) => this.showPreview(blob),
        error: () => this.showPreviewError(),
      });
  }

  private showPreview(blob: Blob): void {
    if (!(blob instanceof Blob) || blob.type !== 'image/png' || blob.size === 0) {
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
