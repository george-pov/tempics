import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { rxResource, takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, map, tap } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import type { CreateImageRequest } from '@app/shared/api/images/models/create-image-request';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { Select } from '@app/shared/components/select/select';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { getRequestErrorMessage } from '@app/shared/request-error-message';
import {
  MAX_TEXT_VALUE_LENGTH,
  type ParameterValueRow,
} from '@app/features/images/models/parameter-value-row';
import { ParameterValueFields } from './parameter-value-fields/parameter-value-fields';

@Component({
  selector: 'app-image-generator-page',
  imports: [Button, ParameterValueFields, ProgressBar, Select],
  templateUrl: './image-generator-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageGeneratorPage {
  private readonly templateApi = inject(TemplateApi);
  private readonly imageApi = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);

  protected readonly templateIdControl = new FormControl('', {
    nonNullable: true,
    validators: Validators.required,
  });
  private readonly templateId = toSignal(this.templateIdControl.valueChanges, {
    initialValue: this.templateIdControl.value,
  });
  protected readonly isGenerating = signal(false);
  protected readonly messages = COMMON_MESSAGES;
  private readonly generationError =
    'Image generation could not be confirmed. Check Images before trying again.';
  protected readonly templateOptions = rxResource({
    stream: () =>
      this.templateApi.getTemplates().pipe(
        map(({ items }) => items.map(({ id, name }) => ({ value: id, label: name }))),
        tap({ error: this.snackbar.onRequestError() }),
      ),
  });
  protected readonly parameters = rxResource({
    params: () => this.templateId() || undefined,
    stream: ({ params }) =>
      this.templateApi
        .getParameters(params)
        .pipe(map(({ items }) => items.map((item) => this.createParameterRow(item)))),
  });

  private createParameterRow(parameter: TemplateParameter): ParameterValueRow {
    const { name, parameterType } = parameter;
    if (parameterType === 'image') {
      return { name, parameterType, file: signal<File | null>(null) };
    }

    const control = new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.pattern(/\S/),
        Validators.maxLength(MAX_TEXT_VALUE_LENGTH),
      ],
    });
    return { name, parameterType, control };
  }

  protected parameterLoadError(): string {
    return getRequestErrorMessage(this.parameters.error());
  }

  protected canGenerate(): boolean {
    return (
      !this.isGenerating() &&
      this.parameters.hasValue() &&
      this.parameters
        .value()
        .every((row) => (row.parameterType === 'text' ? row.control.valid : row.file() !== null))
    );
  }

  protected generateImage(): void {
    const request = this.buildImageRequest();
    if (!request) return;

    this.isGenerating.set(true);
    this.imageApi
      .createImage(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isGenerating.set(false)),
      )
      .subscribe({
        next: ({ id }) => this.showGeneratedImage(id),
        error: this.snackbar.onRequestError(this.generationError),
      });
  }

  private buildImageRequest(): CreateImageRequest | null {
    if (!this.canGenerate()) return null;

    const values = this.parameters.value()!.map((row) => ({
      name: row.name,
      value: row.parameterType === 'text' ? row.control.value : row.file()!,
    }));
    return { templateId: this.templateId(), values };
  }

  private showGeneratedImage(id: string): void {
    this.snackbar.openInfo(this.messages.generated);
    void this.router.navigate(['/images/preview'], { queryParams: { id } });
  }
}
