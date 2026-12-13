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
import type { TemplateDetail } from '@app/shared/api/templates/template-detail';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { DEFAULT_TEMPLATE } from './default-template';
import { TemplateForm, type TemplateDraft } from './template-form/template-form';
import { TemplateParameters } from '@app/pages/template-editor/template-parameters/template-parameters';

type TemplateEditorState =
  | { readonly kind: 'loading' }
  | { readonly kind: 'ready'; readonly detail: TemplateDetail }
  | { readonly kind: 'error' };

@Component({
  selector: 'app-template-editor',
  imports: [ButtonLink, ProgressBar, TemplateParameters, TemplateForm],
  templateUrl: './template-editor.html',
  styleUrl: './template-editor.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateEditor {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  protected readonly routeId = signal<string | null>(null);
  private detailSubscription: Subscription | undefined;
  private saveSubscription: Subscription | undefined;

  protected readonly state = signal<TemplateEditorState>({ kind: 'loading' });

  protected readonly isEditing = computed(() => {
    const current = this.state();
    return current.kind === 'ready' ? current.detail.id !== null : this.routeId() !== null;
  });

  protected readonly isSaving = signal(false);
  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);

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
    this.routeId.set(id);

    if (id === null) {
      this.showTemplate(DEFAULT_TEMPLATE);
      return;
    }

    this.state.set({ kind: 'loading' });
    this.loadTemplate(id);
  }

  private loadTemplate(id: string): void {
    this.detailSubscription = this.api
      .getTemplate(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => this.showTemplate(detail),
        error: () => {
          this.state.set({ kind: 'error' });
          this.snackbar.openError('Could not load this template.');
        },
      });
  }

  private showTemplate(detail: TemplateDetail): void {
    this.state.set({ kind: 'ready', detail });
  }

  protected save(draft: TemplateDraft): void {
    const current = this.state();
    if (current.kind !== 'ready' || this.isSaving() || this.deletePhase() !== null) return;

    const { id } = current.detail;

    this.isSaving.set(true);
    this.saveSubscription = this.submitDraft(id, draft)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: (detail) => this.applySavedTemplate(detail),
        error: () => this.showSaveError(id),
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
    this.showTemplate(detail);
    this.snackbar.openInfo('Template saved.');
  }

  private showSaveError(id: string | null): void {
    this.snackbar.openError(
      id !== null
        ? 'Could not save this template. Your changes are still here.'
        : 'Could not confirm the template was saved. Check Templates before retrying; it may already be on the list.',
    );
  }

  protected deleteTemplate(): void {
    const current = this.state();
    const id = this.routeId();
    if (id === null || current.kind !== 'ready') return;
    if (this.isSaving() || this.deletePhase() !== null) return;

    this.confirmDelete(current.detail.name)
      .pipe(
        filter((action) => action === 'delete' && this.state() === current),
        switchMap(() => this.deleteConfirmedTemplate(id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => this.returnAfterDelete(current),
        error: () => this.showDeleteError(current),
      });
  }

  private confirmDelete(name: string) {
    this.deletePhase.set('confirming');
    return this.dialog.open({
      title: 'Delete template?',
      message: `Delete "${name}" permanently? This cannot be undone.`,
      kind: 'warning',
      actions: [
        { id: 'cancel', label: 'Cancel' },
        { id: 'delete', label: 'Delete template', primary: true, variant: 'destructive' },
      ],
    });
  }

  private deleteConfirmedTemplate(id: string): Observable<void> {
    this.deletePhase.set('deleting');
    return this.api.deleteTemplate(id);
  }

  private returnAfterDelete(selected: TemplateEditorState): void {
    if (this.state() !== selected) return;
    void this.router.navigateByUrl('/templates', { replaceUrl: true });
  }

  private showDeleteError(selected: TemplateEditorState): void {
    if (this.state() !== selected) return;
    this.snackbar.openError('Could not delete the template.');
  }
}
