import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  inject,
  OnDestroy,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { ASSET_IMAGE_TYPES } from '@app/shared/api/image-formats';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { Button } from '@app/shared/components/button/button';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { validateName } from '@app/shared/name-validator';

@Component({
  selector: 'app-asset-editor-page',
  imports: [Button],
  templateUrl: './asset-editor-page.html',
  styleUrl: './asset-editor-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetEditorPage implements OnDestroy {
  private readonly api = inject(AssetApi);
  private readonly router = inject(Router);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly messages = COMMON_MESSAGES;
  protected readonly imageTypes = ASSET_IMAGE_TYPES;
  protected readonly imageHint =
    'Choose a PNG, JPEG, WebP or BMP up to 5 MiB and 2048 x 2048 pixels.';
  protected readonly isSaving = signal(false);
  protected readonly keyValue = signal('');
  protected readonly key = computed(() => validateName(this.keyValue()));
  protected readonly keyError = computed(() => this.keyValue() && this.key().error);
  protected readonly preview = signal<{ file: File; url: string } | null>(null);
  protected readonly hasPendingChanges = computed(() => this.keyValue() !== '' || !!this.preview());
  protected readonly canSave = computed(
    () => !this.isSaving() && !this.key().error && !!this.preview(),
  );

  protected save(): void {
    const image = this.preview();
    if (!image || !this.canSave()) return;

    this.isSaving.set(true);
    this.api
      .createAsset(this.key().value, image.file)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: () => {
          this.snackbar.openInfo(this.messages.saved);
          void this.router.navigate(['/assets']);
        },
        error: (error: unknown) => this.snackbar.openError(this.uploadError(error)),
      });
  }

  private uploadError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      switch (error.status) {
        case HttpStatusCode.Conflict:
          return 'An asset with this key already exists. Choose another key.';
        case HttpStatusCode.PayloadTooLarge:
          return 'The image is too large. Choose a smaller image.';
        case HttpStatusCode.BadRequest:
        case HttpStatusCode.UnsupportedMediaType:
          return this.imageHint;
      }
    }
    return 'Save could not be confirmed. Check Assets before trying again.';
  }

  protected discardChanges(): void {
    this.keyValue.set('');
    this.clearPreview();
  }

  protected selectImage(file: File | undefined): void {
    this.clearPreview();
    if (file) this.preview.set({ file, url: URL.createObjectURL(file) });
  }

  ngOnDestroy(): void {
    this.clearPreview();
  }

  private clearPreview(): void {
    const image = this.preview();
    if (image) URL.revokeObjectURL(image.url);
    this.preview.set(null);
  }
}
