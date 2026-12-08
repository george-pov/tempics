import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { catchError, distinctUntilChanged, EMPTY, finalize, map, of, startWith, switchMap } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import { Button } from '@app/shared/components/button/button';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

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
      switchMap((id) => {
        this.releaseImage();
        if (!id) return of(this.showLoadError());

        return this.api.getImage(id).pipe(
          map(({ blob, filename }) => {
            this.objectUrl = URL.createObjectURL(blob);
            return { kind: 'ready' as const, id, url: this.objectUrl, filename };
          }),
          catchError(() => of(this.showLoadError())),
          startWith({ kind: 'loading' as const }),
        );
      }),
    ),
    { initialValue: { kind: 'loading' as const } },
  );

  constructor() {
    this.destroyRef.onDestroy(() => this.releaseImage());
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

    this.deletePhase.set('confirming');
    this.dialog
      .open({
        title: 'Delete image?',
        message: `Delete "${current.filename}" permanently? This cannot be undone.`,
        kind: 'warning',
        actions: [
          { id: 'cancel', label: 'Cancel' },
          { id: 'delete', label: 'Delete image', primary: true, variant: 'destructive' },
        ],
      })
      .pipe(
        switchMap((action) => {
          if (action !== 'delete' || this.state() !== current) return EMPTY;

          this.deletePhase.set('deleting');
          return this.api.deleteImage(current.id);
        }),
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

  private showLoadError() {
    this.snackbar.openError('Could not load this image.');
    return { kind: 'error' as const };
  }

  private releaseImage(): void {
    if (!this.objectUrl) return;

    URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = undefined;
  }
}
