import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import {
  distinctUntilChanged,
  filter,
  finalize,
  map,
  switchMap,
  type Observable,
  type Subscription,
} from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateDetail } from '@app/shared/api/templates/models/template-detail';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { CollapsiblePanel } from '@app/shared/components/collapsible-panel/collapsible-panel';
import { deleteDialogOptions } from '@app/shared/components/dialog/dialog-options';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { ActionState, type DeleteState } from '@app/shared/models/action-state';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import type { EditorTemplate } from '@app/features/templates/models/editor-template';
import type { TemplateDraft } from '@app/features/templates/models/template-draft';
import { DEFAULT_TEMPLATE } from './default-template';
import { ParameterDefinitions } from './parameter-definitions/parameter-definitions';
import { TemplateForm } from './template-form/template-form';

type TemplateEditorState =
  | { readonly state: ActionState.Loading }
  | { readonly state: ActionState.Ready; readonly detail: EditorTemplate }
  | { readonly state: ActionState.Error };

@Component({
  selector: 'app-template-editor-page',
  imports: [ButtonLink, CollapsiblePanel, ProgressBar, TemplateForm, ParameterDefinitions],
  templateUrl: './template-editor-page.html',
  styleUrl: './template-editor-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateEditorPage {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  protected readonly routeId = signal<string | null>(null);
  private detailSubscription: Subscription | undefined;
  private saveSubscription: Subscription | undefined;

  protected readonly states = ActionState;
  protected readonly templateEditor = signal<TemplateEditorState>({ state: ActionState.Loading });

  protected readonly isEditing = computed(() => {
    const current = this.templateEditor();
    return current.state === ActionState.Ready
      ? current.detail.id !== null
      : this.routeId() !== null;
  });

  protected readonly isSaving = signal(false);
  protected readonly actionState = signal<DeleteState | null>(null);

  constructor() {
    this.route.paramMap
      .pipe(
        map((params) => params.get('id')),
        distinctUntilChanged(),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((id) => this.openTemplate(id));
  }

  private openTemplate(id: string | null): void {
    this.detailSubscription?.unsubscribe();
    this.saveSubscription?.unsubscribe();
    this.actionState.set(null);
    this.routeId.set(id);

    if (id === null) {
      this.setEditorTemplate(DEFAULT_TEMPLATE);
      return;
    }

    this.templateEditor.set({ state: ActionState.Loading });
    this.loadTemplate(id);
  }

  private loadTemplate(id: string): void {
    this.detailSubscription = this.api
      .getTemplate(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => this.setEditorTemplate(detail),
        error: (error: unknown) => {
          this.templateEditor.set({ state: ActionState.Error });
          this.snackbar.openRequestError(error);
        },
      });
  }

  private setEditorTemplate(detail: EditorTemplate): void {
    this.templateEditor.set({ state: ActionState.Ready, detail });
  }

  protected save(draft: TemplateDraft): void {
    const current = this.templateEditor();
    if (current.state !== ActionState.Ready || this.isSaving() || this.actionState() !== null)
      return;

    const { id } = current.detail;

    this.isSaving.set(true);
    this.saveSubscription = this.submitDraft(id, draft)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: (detail) => this.applySavedTemplate(detail),
        error: this.snackbar.onRequestError(this.saveErrorMessage(id)),
      });
  }

  private submitDraft(id: string | null, request: TemplateDraft): Observable<TemplateDetail> {
    if (id === null) {
      return this.api
        .createTemplate(request)
        .pipe(map((summary) => ({ ...summary, template: request.template })));
    }

    return this.api.updateTemplate(id, request).pipe(map(() => ({ ...request, id })));
  }

  private applySavedTemplate(detail: TemplateDetail): void {
    this.setEditorTemplate(detail);
    this.snackbar.openInfo(COMMON_MESSAGES.saved);
  }

  private saveErrorMessage(id: string | null): string {
    return id !== null
      ? `${COMMON_MESSAGES.saveError} Your changes are still here.`
      : 'Could not confirm the template was saved. Check Templates before retrying; it may already be on the list.';
  }

  protected deleteTemplate(): void {
    const current = this.templateEditor();
    const id = this.routeId();
    if (id === null || current.state !== ActionState.Ready) return;
    if (this.isSaving() || this.actionState() !== null) return;

    this.confirmDelete(current.detail.name)
      .pipe(
        filter((action) => action === 'delete' && this.templateEditor() === current),
        switchMap(() => this.deleteConfirmedTemplate(id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (this.templateEditor() === current) this.actionState.set(null);
        }),
      )
      .subscribe({
        next: () => this.returnAfterDelete(current),
        error: (error: unknown) => this.showDeleteError(current, error),
      });
  }

  private confirmDelete(name: string) {
    this.actionState.set(ActionState.Confirming);
    return this.dialog.open(
      deleteDialogOptions(
        'Delete template',
        `Delete "${name}" permanently? This cannot be undone.`,
      ),
    );
  }

  private deleteConfirmedTemplate(id: string): Observable<void> {
    this.actionState.set(ActionState.Deleting);
    return this.api.deleteTemplate(id);
  }

  private returnAfterDelete(selected: TemplateEditorState): void {
    if (this.templateEditor() !== selected) return;
    void this.router.navigateByUrl('/templates', { replaceUrl: true });
  }

  private showDeleteError(selected: TemplateEditorState, error: unknown): void {
    if (this.templateEditor() !== selected) return;
    this.snackbar.openRequestError(error, COMMON_MESSAGES.deleteError);
  }
}
