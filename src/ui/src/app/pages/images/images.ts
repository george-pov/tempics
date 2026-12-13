import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { ImageApi } from '@app/shared/api/images/image-api';
import type { ImageSummary } from '@app/shared/api/images/image-summary';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

type ImagesState =
  | { readonly kind: 'loading' | 'error' }
  | { readonly kind: 'loaded'; readonly items: readonly ImageSummary[] };

@Component({
  selector: 'app-images',
  imports: [ButtonLink, DatePipe, ProgressBar, RouterLink],
  templateUrl: './images.html',
  styleUrl: './images.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Images {
  private readonly api = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackbar = inject(SnackbarService);

  protected readonly state = signal<ImagesState>({ kind: 'loading' });

  constructor() {
    this.loadImages();
  }

  private loadImages(): void {
    this.api
      .getImages()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.state.set({ kind: 'loaded', items }),
        error: () => {
          this.state.set({ kind: 'error' });
          this.snackbar.openError('Could not load your images.');
        },
      });
  }
}
