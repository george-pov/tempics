import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import {
  catchError,
  distinctUntilChanged,
  filter,
  finalize,
  map,
  of,
  startWith,
  switchMap,
  type Observable,
} from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import type { ImageContent } from '@app/shared/api/images/image-content';
import { Button } from '@app/shared/components/button/button';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

type ImagePreviewState =
  | { readonly kind: 'loading' | 'error' }
  | {
      readonly kind: 'ready';
      readonly id: string;
      readonly url: string;
      readonly filename: string;
    };

@Component({
  selector: 'app-image-preview',
  imports: [Button, ProgressBar],
  templateUrl: './image-preview.html',
  styleUrl: './image-preview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImagePreview {
  private readonly api = inject(ImageApi);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private objectUrl: string | undefined;

  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);
  protected readonly state = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(
      map((params) => params.get('id')),
      distinctUntilChanged(),
      switchMap((id) => this.loadImage(id)),
    ),
    { initialValue: { kind: 'loading' as const } },
  );

  constructor() {
    this.destroyRef.onDestroy(() => this.releaseImage());
  }

  private loadImage(id: string | null): Observable<ImagePreviewState> {
    this.releaseImage();
    if (!id) return of(this.showLoadError());

    return this.api.getImage(id).pipe(
      map((image) => this.showImage(id, image)),
      catchError(() => of(this.showLoadError())),
      startWith({ kind: 'loading' as const }),
    );
  }

  private showImage(id: string, { blob, filename }: ImageContent) {
    const url = URL.createObjectURL(blob);
    this.objectUrl = url;
    return { kind: 'ready' as const, id, url, filename };
  }

  private showLoadError() {
    this.snackbar.openError('Could not load this image.');
    return { kind: 'error' as const };
  }

  private releaseImage(): void {
    if (!this.objectUrl) return;

    URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = undefined;
  }

  protected downloadImage(url: string, filename: string): void {
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
  }

  protected deleteImage(): void {
    const current = this.state();
    if (current.kind !== 'ready' || this.deletePhase() !== null) return;

    this.confirmDelete(current.filename)
      .pipe(
        filter((action) => action === 'delete' && this.state() === current),
        switchMap(() => this.deleteConfirmedImage(current.id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => {
          if (this.state() === current) {
            this.snackbar.openInfo('Image deleted.');
            void this.router.navigateByUrl('/images', { replaceUrl: true });
          }
        },
        error: () => {
          if (this.state() === current) {
            this.snackbar.openError('Could not delete this image. Try again.');
          }
        },
      });
  }

  private confirmDelete(filename: string) {
    this.deletePhase.set('confirming');
    return this.dialog.open({
      title: 'Delete image?',
      message: `Delete "${filename}" permanently? This cannot be undone.`,
      kind: 'warning',
      actions: [
        { id: 'cancel', label: 'Cancel' },
        { id: 'delete', label: 'Delete image', primary: true, variant: 'destructive' },
      ],
    });
  }

  private deleteConfirmedImage(id: string): Observable<void> {
    this.deletePhase.set('deleting');
    return this.api.deleteImage(id);
  }
}
