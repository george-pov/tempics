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
import { canRequestPreview, MAX_PREVIEW_BODY_BYTES } from '@app/shared/api/preview/preview-api';
import { Button } from '@app/shared/components/button/button';
import { TextField } from '@app/shared/components/text-field/text-field';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import type { EditorTemplate } from '@app/features/templates/models/editor-template';
import type { TemplateDraft } from '@app/features/templates/models/template-draft';
import { DraftPreview } from '@app/features/templates/template-editor/draft-preview/draft-preview';

const MAX_TEMPLATE_NAME_LENGTH = 100;
const MAX_MARKUP_LENGTH = 16_384;
const FORMATTED_MARKUP_LIMIT = MAX_MARKUP_LENGTH.toLocaleString('en-US');

@Component({
  selector: 'app-template-form',
  imports: [Button, TextField, ProgressBar, DraftPreview],
  templateUrl: './template-form.html',
  styleUrl: './template-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateForm implements OnChanges {
  readonly baseline = input.required<EditorTemplate>();
  readonly isSaving = input.required<boolean>();
  readonly actionState = input.required<DeleteState | null>();
  readonly canDelete = input.required<boolean>();
  readonly saveRequested = output<TemplateDraft>();
  readonly deleteRequested = output<void>();
  private submittedRawName = '';

  protected readonly messages = COMMON_MESSAGES;
  protected readonly nameHint = `Use A-Z, a-z, 0-9, spaces, hyphens, and underscores. Max ${MAX_TEMPLATE_NAME_LENGTH} characters.`;
  protected readonly markupHint = `Preview request: max ${MAX_PREVIEW_BODY_BYTES / 1024} KB. Save: max ${FORMATTED_MARKUP_LIMIT} characters.`;

  protected readonly nameControl = new FormControl('', { nonNullable: true });
  protected readonly markupControl = new FormControl('', { nonNullable: true });

  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  private readonly trimmedName = computed(() => this.nameValue().trim());

  private readonly markupValue = toSignal(this.markupControl.valueChanges, {
    initialValue: this.markupControl.value,
  });

  protected readonly nameError = computed(() => {
    const name = this.trimmedName();
    if (!name) return 'Enter a template name.';
    if (name.length > MAX_TEMPLATE_NAME_LENGTH)
      return `Max ${MAX_TEMPLATE_NAME_LENGTH} characters.`;
    if (/[^A-Za-z0-9 _-]/.test(name))
      return 'Use only A-Z, a-z, 0-9, spaces, hyphens, and underscores.';
    return '';
  });

  protected readonly markupError = computed(() => {
    const markup = this.markupValue();
    if (!markup.trim()) return 'Enter template markup.';
    if (markup.length > MAX_MARKUP_LENGTH) return `Max ${FORMATTED_MARKUP_LIMIT} characters.`;
    return '';
  });

  protected readonly hasPendingChanges = computed(() => {
    const baseline = this.baseline();
    return (
      !this.isSaving() &&
      (this.nameValue() !== baseline.name || this.markupValue() !== baseline.template)
    );
  });

  protected readonly canSave = computed(
    () =>
      this.hasPendingChanges() &&
      !this.nameError() &&
      !this.markupError() &&
      this.actionState() === null,
  );

  protected readonly canPreview = computed(() => canRequestPreview(this.markupValue()));
  protected readonly isDeleting = computed(() => this.actionState() === ActionState.Deleting);

  ngOnChanges(changes: SimpleChanges<TemplateForm>): void {
    if (!changes.baseline) return;

    const { previousValue: previous, currentValue: baseline } = changes.baseline;
    // The first save assigns an ID to the same draft.
    if (previous && (previous.id === null || previous.id === baseline.id)) {
      this.syncSavedDraft(baseline);
    } else {
      this.resetForm(baseline);
    }
  }

  protected save(): void {
    if (!this.canSave()) return;
    this.submittedRawName = this.nameValue();
    this.saveRequested.emit({ name: this.trimmedName(), template: this.markupValue() });
  }

  protected discardChanges(): void {
    if (this.hasPendingChanges()) this.resetForm(this.baseline());
  }

  private resetForm(draft: TemplateDraft): void {
    this.nameControl.reset(draft.name);
    this.markupControl.reset(draft.template);
  }

  private syncSavedDraft(draft: TemplateDraft): void {
    // Compare the raw name before applying the trimmed name returned by Save.
    if (this.nameControl.value === this.submittedRawName) {
      this.nameControl.setValue(draft.name);
      this.nameControl.markAsPristine();
    }
    if (this.markupControl.value === draft.template) {
      this.markupControl.markAsPristine();
    }
  }
}
