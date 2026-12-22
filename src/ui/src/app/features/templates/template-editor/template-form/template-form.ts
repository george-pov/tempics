import {
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
  output,
  signal,
  type OnChanges,
  type SimpleChanges,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { Button } from '@app/shared/components/button/button';
import { TextField } from '@app/shared/components/text-field/text-field';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { validateName } from '@app/shared/name-validator';
import type { EditorTemplate } from '@app/features/templates/models/editor-template';
import type { TemplateDraft } from '@app/features/templates/models/template-draft';
import { DraftPreview } from '@app/features/templates/template-editor/draft-preview/draft-preview';
import { MarkupEditor } from '@app/features/templates/template-editor/markup-editor/markup-editor';

const MAX_MARKUP_LENGTH = 32_768;

@Component({
  selector: 'app-template-form',
  imports: [Button, TextField, MarkupEditor, ProgressBar, DraftPreview],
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
  protected readonly markupHint = `Max ${MAX_MARKUP_LENGTH.toLocaleString('en-US')} characters.`;

  protected readonly nameControl = new FormControl('', { nonNullable: true });
  protected readonly markupControl = new FormControl('', { nonNullable: true });

  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  protected readonly name = computed(() => validateName(this.nameValue(), { allowSpaces: true }));

  private readonly markupValue = toSignal(this.markupControl.valueChanges, {
    initialValue: this.markupControl.value,
  });

  protected readonly markupError = computed(() => {
    const markup = this.markupValue();
    if (!markup.trim()) return 'Enter template markup.';
    if (markup.length > MAX_MARKUP_LENGTH) return this.markupHint;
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
      !this.name().error &&
      !this.markupError() &&
      this.actionState() === null,
  );

  protected readonly canPreview = computed(() => !this.markupError());
  protected readonly isPreviewVisible = signal(false);
  protected readonly isDeleting = computed(() => this.actionState() === ActionState.Deleting);

  ngOnChanges(changes: SimpleChanges<TemplateForm>): void {
    if (!changes.baseline) return;

    const { previousValue: previous, currentValue: baseline } = changes.baseline;
    // The first save assigns an ID to the same draft.
    if (previous && (previous.id === null || previous.id === baseline.id)) {
      this.syncSavedDraft(baseline);
    } else {
      this.isPreviewVisible.set(baseline.id === null);
      this.resetForm(baseline);
    }
  }

  protected showPreview(preview: DraftPreview): void {
    if (!this.canPreview()) return;
    this.isPreviewVisible.set(true);
    preview.renderPreview();
  }

  protected save(): void {
    if (!this.canSave()) return;
    this.submittedRawName = this.nameValue();
    this.saveRequested.emit({ name: this.name().value, template: this.markupValue() });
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
