import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { finalize, type Observable } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { injectDialogForm } from '@app/shared/components/dialog/dialog-form';
import { Input } from '@app/shared/components/input/input';

interface ParameterEditorData {
  readonly title: string;
  readonly templateId: string;
  readonly parameter?: TemplateParameter;
}

@Component({
  selector: 'app-template-parameter-editor',
  imports: [Button, Input],
  templateUrl: './template-parameter-editor.html',
  styleUrl: './template-parameter-editor.scss',
})
export class TemplateParameterEditor {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly dialog = injectDialogForm<ParameterEditorData>();
  protected readonly nameControl = new FormControl(this.dialog.data.parameter?.name ?? '', {
    nonNullable: true,
  });
  private readonly name = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });

  protected readonly isSaving = signal(false);
  protected readonly saveError = signal('');
  protected readonly nameError = computed(() => {
    const name = this.name();
    if (name.length > 64) return 'Max 64 characters.';
    if (name && (!/^[A-Za-z]/.test(name) || /[^A-Za-z0-9_]/.test(name))) {
      return 'Start with a letter. Use only A-Z, a-z, 0-9, and underscores.';
    }
    return '';
  });
  protected readonly canSave = computed(() => {
    const name = this.name();
    return (
      !!name && name !== this.dialog.data.parameter?.name && !this.nameError() && !this.isSaving()
    );
  });

  protected save(event: Event): void {
    event.preventDefault();
    if (!this.canSave()) return;

    const { templateId, parameter } = this.dialog.data;
    const name = this.name();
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
    const duplicateName = error instanceof HttpErrorResponse && error.status === 409;
    this.saveError.set(
      duplicateName
        ? 'A parameter with this name already exists.'
        : 'Could not save the parameter.',
    );
  }
}
