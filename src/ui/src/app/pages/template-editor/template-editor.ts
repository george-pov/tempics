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
import { EMPTY, finalize, map, startWith, Subscription, switchMap } from 'rxjs';
import { ImageRenderApi } from '@app/shared/api/image-render/image-render-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateDetail } from '@app/shared/api/templates/template-detail';
import { Button } from '@app/shared/components/button/button';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { Input } from '@app/shared/components/input/input';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { INITIAL_TEMPLATE_DRAFT } from './template-editor-draft';
import { TemplateParameters } from '@app/pages/template-editor/template-parameters/template-parameters';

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
  protected readonly routeId = signal(this.route.snapshot.paramMap.get('id'));
  private detailSubscription: Subscription | undefined;
  private saveSubscription: Subscription | undefined;
  private previewSubscription: Subscription | undefined;
  private previewRequestId = 0;

  readonly openingDraft = INITIAL_TEMPLATE_DRAFT;
  readonly nameControl = new FormControl(this.routeId() !== null ? '' : this.openingDraft.name, {
    nonNullable: true,
  });
  readonly templateControl = new FormControl(
    this.routeId() !== null ? '' : this.openingDraft.template,
    {
      nonNullable: true,
    },
  );

  private readonly nameValue = toSignal(
    this.nameControl.valueChanges.pipe(startWith(this.nameControl.value)),
    { initialValue: this.nameControl.value },
  );
  private readonly templateValue = toSignal(
    this.templateControl.valueChanges.pipe(startWith(this.templateControl.value)),
    { initialValue: this.templateControl.value },
  );

  protected readonly state = signal<TemplateEditorState>(
    this.routeId() !== null ? { kind: 'loading' } : { kind: 'ready', detail: this.openingDraft },
  );
  protected readonly isEditing = computed(() => {
    const current = this.state();
    return current.kind === 'ready' ? current.detail.id !== null : this.routeId() !== null;
  });
  protected readonly isSaving = signal(false);
  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);
  protected readonly isPreviewing = signal(false);
  protected readonly previewUrl = signal<string | null>(null);
  protected readonly nameError = computed(() => {
    const name = this.nameValue().trim();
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
  protected readonly hasChanges = computed(() => {
    const current = this.state();
    return (
      current.kind === 'ready' &&
      (this.nameValue() !== current.detail.name || this.templateValue() !== current.detail.template)
    );
  });
  protected readonly canCancel = computed(() => this.hasChanges() && !this.isSaving());
  protected readonly canSave = computed(
    () =>
      this.hasChanges() &&
      !this.nameError() &&
      !this.templateError() &&
      !this.isSaving() &&
      this.deletePhase() === null,
  );
  protected readonly canPreview = computed(() => {
    if (this.state().kind !== 'ready') return false;
    const template = this.templateValue();
    return (
      !!template.trim() &&
      template.length <= 2_048 &&
      new TextEncoder().encode(JSON.stringify({ template })).length <= 2_048
    );
  });

  constructor() {
    this.templateControl.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.clearPreview());
    this.destroyRef.onDestroy(() => this.clearPreview());
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const id = params.get('id');
      if (id === this.routeId()) return;
      this.routeId.set(id);
      this.resetForRoute();
    });
    if (this.isEditing()) this.loadTemplate();
  }

  private loadTemplate(): void {
    const id = this.routeId();
    if (id === null) return;

    this.detailSubscription = this.api
      .getTemplate(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (detail) => {
          this.nameControl.setValue(detail.name);
          this.templateControl.setValue(detail.template);
          this.nameControl.markAsPristine();
          this.templateControl.markAsPristine();
          this.state.set({ kind: 'ready', detail });
        },
        error: () => {
          this.state.set({ kind: 'error' });
          this.snackbar.openError('Could not load this template.');
        },
      });
  }

  private resetForRoute(): void {
    this.detailSubscription?.unsubscribe();
    this.saveSubscription?.unsubscribe();
    this.clearPreview();
    this.isSaving.set(false);
    const id = this.routeId();
    const detail = id === null ? this.openingDraft : null;
    this.state.set(detail ? { kind: 'ready', detail } : { kind: 'loading' });
    this.nameControl.setValue(detail?.name ?? '');
    this.templateControl.setValue(detail?.template ?? '');
    this.nameControl.markAsPristine();
    this.nameControl.markAsUntouched();
    this.templateControl.markAsPristine();
    this.templateControl.markAsUntouched();
    if (id !== null) this.loadTemplate();
  }

  protected preview(): void {
    if (!this.canPreview()) return;

    const template = this.templateControl.value;
    this.clearPreview();
    const requestId = this.previewRequestId;
    this.isPreviewing.set(true);
    this.previewSubscription = this.imageRenderApi
      .renderPreview(template)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (this.previewRequestId === requestId) {
            this.isPreviewing.set(false);
            this.previewSubscription = undefined;
          }
        }),
      )
      .subscribe({
        next: (blob) => {
          if (this.previewRequestId !== requestId || this.templateControl.value !== template)
            return;
          if (!(blob instanceof Blob) || blob.type !== 'image/png' || blob.size === 0) {
            this.showPreviewError();
            return;
          }

          try {
            this.previewUrl.set(URL.createObjectURL(blob));
          } catch {
            this.showPreviewError();
          }
        },
        error: () => {
          if (this.previewRequestId === requestId && this.templateControl.value === template) {
            this.showPreviewError();
          }
        },
      });
  }

  protected save(): void {
    const current = this.state();
    if (current.kind !== 'ready' || !this.canSave()) return;

    this.isSaving.set(true);
    const submittedName = this.nameControl.value;
    const draft = {
      name: submittedName.trim(),
      template: this.templateControl.value,
    };
    const { id } = current.detail;
    const request =
      id === null
        ? this.api
            .createTemplate(draft)
            .pipe(map((summary) => ({ ...summary, template: draft.template })))
        : this.api.updateTemplate(id, draft).pipe(map(() => ({ ...draft, id })));
    this.saveSubscription = request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: (detail) => {
          this.state.set({ kind: 'ready', detail });
          if (this.nameControl.value === submittedName) {
            this.nameControl.setValue(detail.name);
            this.nameControl.markAsPristine();
          }
          if (this.templateControl.value === detail.template) this.templateControl.markAsPristine();
          this.snackbar.openInfo('Template saved.');
        },
        error: () => {
          this.snackbar.openError(
            id !== null
              ? 'Could not save this template. Your changes are still here.'
              : 'Could not confirm the template was saved. Check Templates before retrying; it may already be on the list.',
          );
        },
      });
  }

  protected deleteTemplate(): void {
    const current = this.state();
    const id = this.routeId();
    if (id === null || current.kind !== 'ready' || this.isSaving() || this.deletePhase() !== null)
      return;

    this.deletePhase.set('confirming');
    this.dialog
      .open({
        title: 'Delete template?',
        message: `Delete "${current.detail.name}" permanently? This cannot be undone.`,
        kind: 'warning',
        actions: [
          { id: 'cancel', label: 'Cancel' },
          { id: 'delete', label: 'Delete template', primary: true, variant: 'destructive' },
        ],
      })
      .pipe(
        switchMap((action) => {
          if (action !== 'delete' || this.state() !== current) return EMPTY;

          this.deletePhase.set('deleting');
          return this.api.deleteTemplate(id);
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => {
          if (this.state() === current) {
            void this.router.navigateByUrl('/templates', { replaceUrl: true });
          }
        },
        error: () => {
          if (this.state() === current) {
            this.snackbar.openError('Could not delete the template.');
          }
        },
      });
  }

  protected cancel(): void {
    const current = this.state();
    if (current.kind !== 'ready' || !this.canCancel()) return;

    this.clearPreview();
    this.nameControl.setValue(current.detail.name);
    this.templateControl.setValue(current.detail.template);
    this.nameControl.markAsPristine();
    this.nameControl.markAsUntouched();
    this.templateControl.markAsPristine();
    this.templateControl.markAsUntouched();
  }

  private showPreviewError(): void {
    this.snackbar.openError('Could not preview this markup. Check it and try again.');
  }

  private clearPreview(): void {
    this.previewRequestId++;
    this.previewSubscription?.unsubscribe();
    this.previewSubscription = undefined;
    this.isPreviewing.set(false);
    const url = this.previewUrl();
    this.previewUrl.set(null);
    if (url) URL.revokeObjectURL(url);
  }
}
