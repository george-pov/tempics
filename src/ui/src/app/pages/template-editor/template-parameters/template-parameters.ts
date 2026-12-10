import { Component, inject, input } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { catchError, map, of, startWith, switchMap, type Observable } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateParameter } from '@app/shared/api/templates/template-parameter';
import { Button } from '@app/shared/components/button/button';
import { DataTable } from '@app/shared/components/data-table/data-table';
import type { DataTableColumn } from '@app/shared/components/data-table/data-table-column';
import { IconButton } from '@app/shared/components/icon-button/icon-button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';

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
  readonly templateId = input.required<string | null>();

  protected readonly columns: readonly DataTableColumn<TemplateParameter>[] = [
    { key: 'name', header: 'Parameter name' },
  ];

  protected readonly state = toSignal(
    toObservable(this.templateId).pipe(
      switchMap((templateId): Observable<ParameterState> => {
        if (templateId === null) return of({ kind: 'draft' });

        return this.api.getParameters(templateId).pipe(
          map(({ items }): ParameterState => ({ kind: 'ready', items })),
          startWith({ kind: 'loading' } as const),
          catchError(() => of({ kind: 'error' } as const)),
        );
      }),
    ),
    { initialValue: { kind: 'draft' } as const },
  );
}
