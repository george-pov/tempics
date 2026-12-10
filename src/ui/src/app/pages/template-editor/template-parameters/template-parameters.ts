import { Component, DestroyRef, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import {
  catchError,
  EMPTY,
  finalize,
  map,
  of,
  startWith,
  Subject,
  switchMap,
  type Observable,
} from 'rxjs';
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
export class TemplateParameters {
  private readonly api = inject(TemplateApi);
  private readonly dialog = inject(DialogService);
  private readonly snackbar = inject(SnackbarService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refresh = new Subject<void>();
  private readonly heading = viewChild.required<ElementRef<HTMLHeadingElement>>('heading');
  readonly templateId = input.required<string | null>();
  protected readonly deletePhase = signal<'confirming' | 'deleting' | null>(null);

  protected readonly columns: readonly DataTableColumn<TemplateParameter>[] = [
    { key: 'name', header: 'Parameter name' },
  ];

  protected readonly state = toSignal(
    toObservable(this.templateId).pipe(
      switchMap((templateId): Observable<ParameterState> => {
        if (templateId === null) return of({ kind: 'draft' });

        return this.refresh.pipe(
          startWith(undefined),
          switchMap(() =>
            this.api.getParameters(templateId).pipe(
              map(({ items }): ParameterState => ({ kind: 'ready', items })),
              startWith({ kind: 'loading' } as const),
              catchError(() => of({ kind: 'error' } as const)),
            ),
          ),
        );
      }),
    ),
    { initialValue: { kind: 'draft' } as const },
  );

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
        this.refresh.next();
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
        switchMap((action) => {
          if (action !== 'delete' || this.templateId() !== templateId) return EMPTY;

          this.heading().nativeElement.focus();
          this.deletePhase.set('deleting');
          return this.api.deleteParameter(templateId, parameter.id);
        }),
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.deletePhase.set(null)),
      )
      .subscribe({
        next: () => {
          if (this.templateId() === templateId) this.refresh.next();
        },
        error: () => {
          if (this.templateId() === templateId) {
            this.snackbar.openError('Could not delete this parameter.');
          }
        },
      });
  }
}
