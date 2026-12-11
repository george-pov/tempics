import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateSummary } from '@app/shared/api/templates/template-summary';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

type TemplatesState =
  | { readonly kind: 'loading' | 'error' }
  | { readonly kind: 'loaded'; readonly items: readonly TemplateSummary[] };

@Component({
  selector: 'app-templates',
  imports: [ButtonLink, ProgressBar, RouterLink],
  templateUrl: './templates.html',
  styleUrl: './templates.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Templates {
  private readonly api = inject(TemplateApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackbar = inject(SnackbarService);

  protected readonly state = signal<TemplatesState>({ kind: 'loading' });

  constructor() {
    this.loadTemplates();
  }

  private loadTemplates(): void {
    this.api
      .getTemplates()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.state.set({ kind: 'loaded', items }),
        error: () => {
          this.state.set({ kind: 'error' });
          this.snackbar.openError('Could not load your templates.');
        },
      });
  }
}
