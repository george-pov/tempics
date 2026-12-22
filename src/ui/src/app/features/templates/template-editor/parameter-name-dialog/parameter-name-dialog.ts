import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, linkedSignal, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { finalize, type Observable } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { ParameterType } from '@app/shared/api/templates/models/parameter-type';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { injectDialogForm } from '@app/shared/components/dialog/dialog-form';
import { Select } from '@app/shared/components/select/select';
import type { SelectOption } from '@app/shared/components/select/select-option';
import { TextField } from '@app/shared/components/text-field/text-field';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { validateName } from '@app/shared/name-validator';
import { getRequestErrorMessage } from '@app/shared/request-error-message';
import type { ParameterNameDialogData } from '@app/features/templates/models/parameter-name-dialog-data';

@Component({
  selector: 'app-parameter-name-dialog',
  imports: [Button, Select, TextField],
  templateUrl: './parameter-name-dialog.html',
  styleUrl: './parameter-name-dialog.scss',
})
export class ParameterNameDialog {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly messages = COMMON_MESSAGES;
  protected readonly dialog = injectDialogForm<ParameterNameDialogData, TemplateParameter>();
  protected readonly nameControl = new FormControl(this.dialog.data.parameter?.name ?? '', {
    nonNullable: true,
  });
  protected readonly typeOptions: readonly SelectOption<ParameterType>[] = [
    { value: 'text', label: 'Text' },
    { value: 'image', label: 'Image' },
  ];
  protected readonly typeControl = new FormControl<ParameterType>(
    this.dialog.data.parameter?.parameterType ?? 'text',
    { nonNullable: true },
  );
  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  private readonly typeValue = toSignal(this.typeControl.valueChanges, {
    initialValue: this.typeControl.value,
  });

  protected readonly isSaving = signal(false);
  protected readonly saveError = linkedSignal({
    source: () => [this.nameValue(), this.typeValue()],
    computation: () => '',
  });
  protected readonly name = computed(() => validateName(this.nameValue()));
  protected readonly canSave = computed(() => {
    const { parameter } = this.dialog.data;
    const { value, error } = this.name();
    const hasChanges = value !== parameter?.name || this.typeValue() !== parameter?.parameterType;
    return !error && hasChanges && !this.isSaving();
  });

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) return;

    this.saveError.set('');
    this.setSaving(true);

    this.saveParameter()
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.setSaving(false)),
      )
      .subscribe({
        next: (saved) => this.dialog.close(saved),
        error: (error: unknown) => this.saveError.set(this.saveErrorMessage(error)),
      });
  }

  private saveParameter(): Observable<TemplateParameter> {
    const { templateId, parameter } = this.dialog.data;
    const name = this.name().value;
    const parameterType = this.typeValue();
    const draft = { name, parameterType };
    if (!parameter) return this.api.createParameter(templateId, draft);

    const request = parameterType === parameter.parameterType ? { name } : draft;
    return this.api.updateParameter(templateId, parameter.name, request);
  }

  private setSaving(isSaving: boolean): void {
    this.isSaving.set(isSaving);
    this.dialog.setDismissible(!isSaving);
    if (isSaving) {
      this.nameControl.disable();
      this.typeControl.disable();
    } else {
      this.nameControl.enable();
      this.typeControl.enable();
    }
  }

  private saveErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === HttpStatusCode.Conflict) {
        return 'A parameter with this name already exists.';
      }
      if (error.status === HttpStatusCode.PayloadTooLarge) {
        return 'The parameter list is too large. Shorten names or remove unused parameters.';
      }
      if (error.status === HttpStatusCode.BadRequest && this.isImageLimit(error.error)) {
        return 'A template can have up to 4 image parameters.';
      }
    }
    return getRequestErrorMessage(error, this.messages.saveError);
  }

  private isImageLimit(problem: unknown): boolean {
    return (
      typeof problem === 'object' &&
      problem !== null &&
      'code' in problem &&
      problem.code === 'image_parameter_limit'
    );
  }
}
