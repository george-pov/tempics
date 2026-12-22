import { TitleCasePipe } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  output,
  signal,
  type OnChanges,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap, type Observable, type Subscription } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { CopyableCode } from '@app/shared/components/copyable-code/copyable-code';
import { DataTable } from '@app/shared/components/data-table/data-table';
import { deleteDialogOptions } from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { IconButton } from '@app/shared/components/icon-button/icon-button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { getRequestErrorMessage } from '@app/shared/request-error-message';
import type { ParameterNameDialogData } from '@app/features/templates/models/parameter-name-dialog-data';
import { ParameterNameDialog } from '@app/features/templates/template-editor/parameter-name-dialog/parameter-name-dialog';

const DRAFT_STATE = 'draft';

type ParameterListState =
  | { readonly state: typeof DRAFT_STATE | ActionState.Loading }
  | { readonly state: ActionState.Error; readonly message: string }
  | { readonly state: ActionState.Ready; readonly items: readonly TemplateParameter[] };

@Component({
  selector: 'app-parameter-definitions',
  imports: [Button, CopyableCode, DataTable, IconButton, ProgressBar, TitleCasePipe],
  templateUrl: './parameter-definitions.html',
  styleUrl: './parameter-definitions.scss',
})
export class ParameterDefinitions implements OnChanges {
  private readonly api = inject(TemplateApi);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);
  private listSubscription: Subscription | undefined;
  readonly templateId = input.required<string | null>();
  readonly headingFocusRequested = output<void>();
  protected readonly messages = COMMON_MESSAGES;
  private readonly actionState = signal<DeleteState | null>(null);
  protected readonly isDeleting = computed(() => this.actionState() === ActionState.Deleting);

  protected readonly states = ActionState;
  protected readonly draftState = DRAFT_STATE;
  protected readonly parameterList = signal<ParameterListState>({ state: DRAFT_STATE });

  ngOnChanges(): void {
    const templateId = this.templateId();
    this.parameterList.set({ state: templateId === null ? DRAFT_STATE : ActionState.Loading });
    this.refreshParameters(templateId);
  }

  private refreshParameters(templateId: string | null): void {
    this.listSubscription?.unsubscribe();
    if (templateId === null) return;

    this.listSubscription = this.api
      .getParameters(templateId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.parameterList.set({ state: ActionState.Ready, items }),
        error: (error: unknown) =>
          this.parameterList.set({
            state: ActionState.Error,
            message: getRequestErrorMessage(error),
          }),
      });
  }

  protected parameterReference(parameter: TemplateParameter): string {
    return parameter.parameterType === 'image'
      ? `{DynamicResource Parameter_${parameter.name}}`
      : `[[${parameter.name}]]`;
  }

  protected openParameterDialog(parameter?: TemplateParameter): void {
    const templateId = this.templateId();
    if (templateId === null) return;

    this.dialog
      .openForm<ParameterNameDialogData, TemplateParameter>(
        ParameterNameDialog,
        { title: parameter ? 'Edit parameter' : 'Add parameter', templateId, parameter },
        'app-text-field input',
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((saved) => {
        if (!saved || this.templateId() !== templateId) return;

        if (!parameter) {
          this.refreshParameters(templateId);
          return;
        }

        this.headingFocusRequested.emit();
        this.replaceParameter(templateId, parameter.name, saved);
      });
  }

  private replaceParameter(templateId: string, name: string, saved: TemplateParameter): void {
    const current = this.parameterList();
    if (current.state === ActionState.Ready) {
      const items = current.items.map((item) => (item.name === name ? saved : item));
      this.parameterList.set({ state: ActionState.Ready, items });
    }

    // An earlier add or delete may still be refreshing the list with pre-edit values.
    if (!this.listSubscription?.closed || current.state !== ActionState.Ready) {
      this.refreshParameters(templateId);
    }
  }

  protected deleteParameter(parameter: TemplateParameter): void {
    const templateId = this.templateId();
    if (templateId === null || this.actionState() !== null) return;

    this.confirmDelete(parameter.name)
      .pipe(
        filter((action) => action === 'delete' && this.templateId() === templateId),
        switchMap(() => this.deleteConfirmedParameter(templateId, parameter.name)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.actionState.set(null)),
      )
      .subscribe({
        next: () => this.refreshAfterDelete(templateId),
        error: (error: unknown) => this.showDeleteError(templateId, error),
      });
  }

  private confirmDelete(name: string) {
    this.actionState.set(ActionState.Confirming);
    return this.dialog.open(
      deleteDialogOptions('Delete parameter', `Delete "${name}" from this template?`),
    );
  }

  private deleteConfirmedParameter(templateId: string, parameterName: string): Observable<void> {
    this.headingFocusRequested.emit();
    this.actionState.set(ActionState.Deleting);
    return this.api.deleteParameter(templateId, parameterName);
  }

  private refreshAfterDelete(templateId: string): void {
    if (this.templateId() === templateId) this.refreshParameters(templateId);
  }

  private showDeleteError(templateId: string, error: unknown): void {
    if (this.templateId() !== templateId) return;
    this.snackbar.openRequestError(error, this.messages.deleteError);
  }
}
