import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateSummary } from '@app/shared/api/templates/template-summary';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

type TemplatesState =
  | { readonly kind: 'loading' }
  | { readonly kind: 'loaded'; readonly items: readonly TemplateSummary[] }
  | { readonly kind: 'error' };

@Component({
  selector: 'app-templates',
  imports: [ButtonLink, ProgressBar, RouterLink],
  templateUrl: './templates.html',
  styleUrl: './templates.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Templates {
  private readonly snackbar = inject(SnackbarService);

  protected readonly state = toSignal(
    inject(TemplateApi)
      .listTemplates()
      .pipe(
        map(({ items }): TemplatesState => ({ kind: 'loaded', items })),
        catchError(() => {
          this.snackbar.openError('Could not load your templates.');
          return of({ kind: 'error' as const });
        }),
      ),
    { initialValue: { kind: 'loading' } as const },
  );
}
