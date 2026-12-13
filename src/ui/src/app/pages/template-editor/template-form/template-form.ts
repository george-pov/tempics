import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  type OnChanges,
  type SimpleChanges,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { canRequestPreview } from '@app/shared/api/image-render/image-render-api';
import type { TemplateDetail } from '@app/shared/api/templates/template-detail';
import { Button } from '@app/shared/components/button/button';
import { Input } from '@app/shared/components/input/input';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { TemplatePreview } from '@app/pages/template-editor/template-preview/template-preview';

export type TemplateDraft = Pick<TemplateDetail, 'name' | 'template'>;

@Component({
  selector: 'app-template-form',
  imports: [Button, Input, ProgressBar, TemplatePreview],
  templateUrl: './template-form.html',
  styleUrl: './template-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateForm implements OnChanges {
  readonly detail = input.required<TemplateDetail>();
  readonly saving = input.required<boolean>();
  readonly deletePhase = input.required<'confirming' | 'deleting' | null>();
  readonly allowDelete = input.required<boolean>();
  readonly saveRequested = output<TemplateDraft>();
  readonly deleteRequested = output<void>();
  private submittedName = '';

  protected readonly nameControl = new FormControl('', { nonNullable: true });
  protected readonly templateControl = new FormControl('', { nonNullable: true });

  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  private readonly trimmedName = computed(() => this.nameValue().trim());

  private readonly templateValue = toSignal(this.templateControl.valueChanges, {
    initialValue: this.templateControl.value,
  });

  protected readonly nameError = computed(() => {
    const name = this.trimmedName();
    if (!name) return 'Enter a template name.';
    if (name.length > 100) return 'Max 100 characters.';
    if (/[^A-Za-z0-9 _-]/.test(name))
      return 'Use only A-Z, a-z, 0-9, spaces, hyphens, and underscores.';
    return '';
  });

  protected readonly templateError = computed(() => {
    const template = this.templateValue();
    if (!template.trim()) return 'Enter template markup.';
    if (template.length > 16_384) return 'Max 16,384 characters.';
    return '';
  });

  protected readonly canActOnDraft = computed(() => {
    const detail = this.detail();
    return (
      !this.saving() &&
      (this.nameValue() !== detail.name || this.templateValue() !== detail.template)
    );
  });

  protected readonly canSave = computed(
    () =>
      this.canActOnDraft() &&
      !this.nameError() &&
      !this.templateError() &&
      this.deletePhase() === null,
  );

  protected readonly canPreview = computed(() => canRequestPreview(this.templateValue()));

  ngOnChanges(changes: SimpleChanges<TemplateForm>): void {
    const change = changes.detail;
    if (!change) return;
    const previous = change.previousValue;
    const detail = this.detail();
    // The first save assigns an ID to the same draft. Keep any edits made during the request.
    if (!previous || (previous.id !== null && previous.id !== detail.id)) {
      this.resetForm(detail);
      return;
    }
    if (this.nameControl.value === this.submittedName) {
      this.nameControl.setValue(detail.name);
      this.nameControl.markAsPristine();
    }
    if (this.templateControl.value === detail.template) {
      this.templateControl.markAsPristine();
    }
  }

  protected save(): void {
    if (!this.canSave()) return;
    this.submittedName = this.nameValue();
    this.saveRequested.emit({ name: this.trimmedName(), template: this.templateValue() });
  }

  protected cancel(): void {
    if (this.canActOnDraft()) this.resetForm(this.detail());
  }

  private resetForm(draft: TemplateDraft): void {
    this.nameControl.reset(draft.name);
    this.templateControl.reset(draft.template);
  }
}
