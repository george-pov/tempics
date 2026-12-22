import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  signal,
} from '@angular/core';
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
import type { ImageContent } from '@app/shared/api/images/models/image-content';
import { Button } from '@app/shared/components/button/button';
import { deleteDialogOptions } from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';
import { COMMON_MESSAGES } from '@app/shared/common-messages';

type ImageViewerState =
  | { readonly state: ActionState.Loading | ActionState.Error }
  | {
      readonly state: ActionState.Ready;
      readonly id: string;
      readonly url: string;
      readonly filename: string;
    };

@Component({
  selector: 'app-image-viewer-page',
  imports: [Button, ProgressBar],
  templateUrl: './image-viewer-page.html',
  styleUrl: './image-viewer-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageViewerPage {
  private readonly api = inject(ImageApi);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private objectUrl: string | undefined;

  private readonly actionState = signal<DeleteState | null>(null);
  protected readonly messages = COMMON_MESSAGES;
  protected readonly isDeleting = computed(() => this.actionState() === ActionState.Deleting);
  protected readonly states = ActionState;
  protected readonly imageViewer = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(
      map((params) => params.get('id')),
      distinctUntilChanged(),
      switchMap((id) => this.loadImage(id)),
    ),
    { initialValue: { state: ActionState.Loading as const } },
  );

  constructor() {
    this.destroyRef.onDestroy(() => this.revokeImageUrl());
  }

  private loadImage(id: string | null): Observable<ImageViewerState> {
    this.revokeImageUrl();
    this.actionState.set(null);
    if (!id) return of(this.showLoadError());

    return this.api.getImageContent(id).pipe(
      map((image) => this.createViewerState(id, image)),
      catchError((error: unknown) => of(this.showLoadError(error))),
      startWith({ state: ActionState.Loading as const }),
    );
  }

  private createViewerState(id: string, { blob, filename }: ImageContent) {
    const url = URL.createObjectURL(blob);
    this.objectUrl = url;
    return { state: ActionState.Ready as const, id, url, filename };
  }

  private showLoadError(error?: unknown) {
    this.snackbar.openRequestError(error);
    return { state: ActionState.Error as const };
  }

  private revokeImageUrl(): void {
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
    const current = this.imageViewer();
    if (current.state !== ActionState.Ready || this.actionState() !== null) return;

    this.confirmDelete(current.filename)
      .pipe(
        filter((action) => action === 'delete' && this.imageViewer() === current),
        switchMap(() => this.deleteConfirmedImage(current.id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (this.imageViewer() === current) this.actionState.set(null);
        }),
      )
      .subscribe({
        next: () => {
          if (this.imageViewer() === current) {
            this.snackbar.openInfo(this.messages.deleted);
            void this.router.navigateByUrl('/images', { replaceUrl: true });
          }
        },
        error: (error: unknown) => {
          if (this.imageViewer() === current) {
            this.snackbar.openRequestError(error, this.messages.deleteError);
          }
        },
      });
  }

  private confirmDelete(filename: string) {
    this.actionState.set(ActionState.Confirming);
    return this.dialog.open(
      deleteDialogOptions(
        'Delete image',
        `Delete "${filename}" permanently? This cannot be undone.`,
      ),
    );
  }

  private deleteConfirmedImage(id: string): Observable<void> {
    this.actionState.set(ActionState.Deleting);
    return this.api.deleteImage(id);
  }
}
