import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { ASSET_IMAGE_TYPES } from '@app/shared/api/image-formats';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { Button } from '@app/shared/components/button/button';
import { FilePicker } from '@app/shared/components/file-picker/file-picker';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { TextField } from '@app/shared/components/text-field/text-field';
import { validateName } from '@app/shared/name-validator';

@Component({
  selector: 'app-asset-upload-page',
  imports: [Button, FilePicker, TextField],
  templateUrl: './asset-upload-page.html',
  styleUrl: './asset-upload-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetUploadPage {
  private readonly api = inject(AssetApi);
  private readonly router = inject(Router);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly messages = COMMON_MESSAGES;
  protected readonly imageTypes = ASSET_IMAGE_TYPES;
  protected readonly imageHint =
    'Choose a PNG, JPEG, WebP or BMP up to 5 MiB and 2048 x 2048 pixels.';
  protected readonly isSaving = signal(false);
  protected readonly keyControl = new FormControl('', {
    nonNullable: true,
    validators: Validators.required,
  });
  private readonly keyValue = toSignal(this.keyControl.valueChanges, {
    initialValue: this.keyControl.value,
  });
  protected readonly key = computed(() => validateName(this.keyValue()));
  protected readonly keyError = computed(() => this.keyValue() && this.key().error);
  protected readonly file = signal<File | null>(null);
  protected readonly previewUrl = signal<string | null>(null);
  protected readonly canCancel = computed(
    () => !this.isSaving() && (!!this.keyValue() || !!this.file()),
  );
  protected readonly canSave = computed(
    () => !this.isSaving() && !this.key().error && !!this.file(),
  );

  constructor() {
    effect((onCleanup) => {
      const file = this.file();
      const url = file ? URL.createObjectURL(file) : null;
      this.previewUrl.set(url);
      if (url) onCleanup(() => URL.revokeObjectURL(url));
    });
  }

  protected save(): void {
    const file = this.file();
    if (!file || !this.canSave()) return;

    this.isSaving.set(true);
    this.keyControl.disable();
    this.api
      .createAsset(this.key().value, file)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          this.isSaving.set(false);
          this.keyControl.enable();
        }),
      )
      .subscribe({
        next: () => {
          this.snackbar.openInfo(this.messages.saved);
          void this.router.navigate(['/assets']);
        },
        error: (error: unknown) => this.snackbar.openRequestError(error, this.uploadError(error)),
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
    this.keyControl.reset();
    this.file.set(null);
  }
}
