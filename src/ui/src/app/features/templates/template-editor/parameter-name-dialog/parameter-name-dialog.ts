import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { finalize, type Observable } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { injectDialogForm } from '@app/shared/components/dialog/dialog-form';
import { TextField } from '@app/shared/components/text-field/text-field';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import type { ParameterNameDialogData } from '@app/features/templates/models/parameter-name-dialog-data';

const MAX_PARAMETER_NAME_LENGTH = 64;

@Component({
  selector: 'app-parameter-name-dialog',
  imports: [Button, TextField],
  templateUrl: './parameter-name-dialog.html',
  styleUrl: './parameter-name-dialog.scss',
})
export class ParameterNameDialog {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly messages = COMMON_MESSAGES;
  protected readonly dialog = injectDialogForm<ParameterNameDialogData>();
  protected readonly nameHint = `Start with a letter. Use letters, digits, and underscores. Max ${MAX_PARAMETER_NAME_LENGTH} characters.`;
  protected readonly nameControl = new FormControl(this.dialog.data.parameter?.name ?? '', {
    nonNullable: true,
  });
  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });

  protected readonly isSaving = signal(false);
  protected readonly saveError = signal('');
  protected readonly nameError = computed(() => {
    const name = this.nameValue();
    if (name.length > MAX_PARAMETER_NAME_LENGTH)
      return `Max ${MAX_PARAMETER_NAME_LENGTH} characters.`;
    if (name && (!/^[A-Za-z]/.test(name) || /[^A-Za-z0-9_]/.test(name))) {
      return 'Start with a letter. Use only A-Z, a-z, 0-9, and underscores.';
    }
    return '';
  });
  protected readonly canSave = computed(() => {
    const name = this.nameValue();
    return (
      !!name && name !== this.dialog.data.parameter?.name && !this.nameError() && !this.isSaving()
    );
  });

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) return;

    const { templateId, parameter } = this.dialog.data;
    const name = this.nameValue();
    this.saveError.set('');
    this.setSaving(true);

    const request: Observable<TemplateParameter | void> = parameter
      ? this.api.updateParameter(templateId, parameter.id, name)
      : this.api.createParameter(templateId, name);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.setSaving(false)),
      )
      .subscribe({
        next: () => this.dialog.close(true),
        error: (error: unknown) => this.showSaveError(error),
      });
  }

  private setSaving(isSaving: boolean): void {
    this.isSaving.set(isSaving);
    this.dialog.setDismissible(!isSaving);
    if (isSaving) {
      this.nameControl.disable();
    } else {
      this.nameControl.enable();
    }
  }

  private showSaveError(error: unknown): void {
    const isDuplicateName =
      error instanceof HttpErrorResponse && error.status === HttpStatusCode.Conflict;
    this.saveError.set(
      isDuplicateName ? 'A parameter with this name already exists.' : this.messages.saveError,
    );
  }
}
