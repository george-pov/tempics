import {
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
  type OnChanges,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter, finalize, switchMap, type Subscription } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { DataTable } from '@app/shared/components/data-table/data-table';
import type { DataTableColumn } from '@app/shared/components/data-table/data-table-column';
import { DialogService } from '@app/shared/components/dialog/dialog-service';
import { IconButton } from '@app/shared/components/icon-button/icon-button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { TemplateParameterEditor } from '@app/pages/template-editor/template-parameter-editor/template-parameter-editor';

type ParameterState =
  | { readonly kind: 'draft' | 'loading' | 'error' }
  | { readonly kind: 'ready'; readonly items: readonly TemplateParameter[] };

@Component({
  selector: 'app-template-parameters',
  imports: [Button, DataTable, IconButton, ProgressBar],
  templateUrl: './template-parameters.html',
  styleUrl: './template-parameters.scss',
})
export class TemplateParameters implements OnChanges {
  private readonly api = inject(TemplateApi);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);
  private listRequest: Subscription | undefined;
  private readonly heading = viewChild.required<ElementRef<HTMLHeadingElement>>('heading');
  readonly templateId = input.required<string | null>();
  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);

  protected readonly columns: readonly DataTableColumn<TemplateParameter>[] = [
    { key: 'name', header: 'Parameter name' },
  ];

  protected readonly state = signal<ParameterState>({ kind: 'draft' });

  ngOnChanges(): void {
    const templateId = this.templateId();
    this.state.set({ kind: templateId === null ? 'draft' : 'loading' });
    this.refreshParameters(templateId);
  }

  private refreshParameters(templateId: string | null): void {
    this.listRequest?.unsubscribe();
    if (templateId === null) return;

    this.listRequest = this.api
      .getParameters(templateId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.state.set({ kind: 'ready', items }),
        error: () => this.state.set({ kind: 'error' }),
      });
  }

  protected openEditor(parameter?: TemplateParameter): void {
    const templateId = this.templateId();
    if (templateId === null) return;

    this.dialog
      .openForm(
        TemplateParameterEditor,
        { title: parameter ? 'Edit parameter' : 'Add parameter', templateId, parameter },
        'app-input input',
      )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((saved) => {
        if (!saved || this.templateId() !== templateId) return;

        if (parameter) this.heading().nativeElement.focus();
        this.refreshParameters(templateId);
      });
  }

  protected deleteParameter(parameter: TemplateParameter): void {
    const templateId = this.templateId();
    if (templateId === null || this.deletePhase() !== null) return;

    this.deletePhase.set('confirming');
    this.dialog
      .open({
        title: 'Delete parameter?',
        message: `Delete "${parameter.name}" from this template?`,
        kind: 'warning',
        actions: [
          { id: 'cancel', label: 'Cancel' },
          { id: 'delete', label: 'Delete parameter', primary: true, variant: 'destructive' },
        ],
      })
      .pipe(
        filter((action) => action === 'delete' && this.templateId() === templateId),
        switchMap(() => {
          this.heading().nativeElement.focus();
          this.deletePhase.set('deleting');
          return this.api.deleteParameter(templateId, parameter.id);
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => {
          if (this.templateId() === templateId) this.refreshParameters(templateId);
        },
        error: () => {
          if (this.templateId() === templateId) {
            this.snackbar.openError('Could not delete this parameter.');
          }
        },
      });
  }
}
