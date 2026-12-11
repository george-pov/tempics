import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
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
import { canRequestPreview, ImageRenderApi } from '@app/shared/api/image-render/image-render-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateDetail } from '@app/shared/api/templates/template-detail';
import { Button } from '@app/shared/components/button/button';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { Input } from '@app/shared/components/input/input';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { DEFAULT_TEMPLATE } from './default-template';
import { TemplateParameters } from '@app/pages/template-editor/template-parameters/template-parameters';

type TemplateDraft = Pick<TemplateDetail, 'name' | 'template'>;

type TemplateEditorState =
  | { readonly kind: 'loading' }
  | { readonly kind: 'ready'; readonly detail: TemplateDetail }
  | { readonly kind: 'error' };

@Component({
  selector: 'app-template-editor',
  imports: [Button, ButtonLink, Input, ProgressBar, TemplateParameters],
  templateUrl: './template-editor.html',
  styleUrl: './template-editor.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateEditor {
  private readonly api = inject(TemplateApi);
  private readonly imageRenderApi = inject(ImageRenderApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  protected readonly routeId = signal<string | null>(null);
  private detailSubscription: Subscription | undefined;
  private saveSubscription: Subscription | undefined;
  private previewSubscription: Subscription | undefined;

  readonly nameControl = new FormControl('', { nonNullable: true });
  readonly templateControl = new FormControl('', { nonNullable: true });

  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  private readonly trimmedName = computed(() => this.nameValue().trim());

  private readonly templateValue = toSignal(this.templateControl.valueChanges, {
    initialValue: this.templateControl.value,
  });

  protected readonly state = signal<TemplateEditorState>({ kind: 'loading' });

  protected readonly isEditing = computed(() => {
    const current = this.state();
    return current.kind === 'ready' ? current.detail.id !== null : this.routeId() !== null;
  });

  protected readonly isSaving = signal(false);
  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);
  protected readonly isPreviewing = signal(false);
  protected readonly previewUrl = signal<string | null>(null);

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
    const current = this.state();
    return (
      current.kind === 'ready' &&
      !this.isSaving() &&
      (this.nameValue() !== current.detail.name || this.templateValue() !== current.detail.template)
    );
  });

  protected readonly canSave = computed(
    () =>
      this.canActOnDraft() &&
      !this.nameError() &&
      !this.templateError() &&
      this.deletePhase() === null,
  );

  protected readonly canPreview = computed(
    () => this.state().kind === 'ready' && canRequestPreview(this.templateValue()),
  );

  constructor() {
    this.templateControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.clearPreview());

    this.destroyRef.onDestroy(() => this.clearPreview());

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
    this.clearPreview();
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
    this.resetForm(detail);
    this.state.set({ kind: 'ready', detail });
  }

  private resetForm(draft: TemplateDraft): void {
    this.nameControl.reset(draft.name);
    this.templateControl.reset(draft.template);
  }

  protected renderPreview(): void {
    if (!this.canPreview()) return;

    this.clearPreview();
    this.isPreviewing.set(true);
    this.previewSubscription = this.imageRenderApi
      .renderPreview(this.templateControl.value)
      .pipe(finalize(() => this.isPreviewing.set(false)))
      .subscribe({
        next: (blob) => this.showPreview(blob),
        error: () => this.showPreviewError(),
      });
  }

  private showPreview(blob: Blob): void {
    if (!(blob instanceof Blob) || blob.type !== 'image/png' || blob.size === 0) {
      this.showPreviewError();
      return;
    }

    try {
      this.previewUrl.set(URL.createObjectURL(blob));
    } catch {
      this.showPreviewError();
    }
  }

  private showPreviewError(): void {
    this.snackbar.openError('Could not preview this markup. Check it and try again.');
  }

  private clearPreview(): void {
    this.previewSubscription?.unsubscribe();
    this.previewSubscription = undefined;

    const url = this.previewUrl();
    if (url) URL.revokeObjectURL(url);
    this.previewUrl.set(null);
  }

  protected save(): void {
    const current = this.state();
    if (current.kind !== 'ready' || !this.canSave()) return;

    const submittedName = this.nameValue();
    const draft = { name: this.trimmedName(), template: this.templateValue() };
    const { id } = current.detail;

    this.isSaving.set(true);
    this.saveSubscription = this.submitDraft(id, draft)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: (detail) => this.applySavedTemplate(detail, submittedName),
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

  private applySavedTemplate(detail: TemplateDetail, submittedName: string): void {
    this.state.set({ kind: 'ready', detail });
    if (this.nameControl.value === submittedName) {
      this.nameControl.setValue(detail.name);
      this.nameControl.markAsPristine();
    }
    if (this.templateControl.value === detail.template) {
      this.templateControl.markAsPristine();
    }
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
    if (id === null || current.kind !== 'ready' || this.isSaving() || this.deletePhase() !== null)
      return;

    const isCurrentTemplate = () => this.state() === current;
    this.confirmDelete(current.detail.name)
      .pipe(
        filter((action) => action === 'delete' && isCurrentTemplate()),
        switchMap(() => this.deleteConfirmedTemplate(id)),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => {
          if (isCurrentTemplate()) {
            void this.router.navigateByUrl('/templates', { replaceUrl: true });
          }
        },
        error: () => {
          if (isCurrentTemplate()) {
            this.snackbar.openError('Could not delete the template.');
          }
        },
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

  protected cancel(): void {
    const current = this.state();
    if (current.kind !== 'ready' || !this.canActOnDraft()) return;

    this.resetForm(current.detail);
  }
}
