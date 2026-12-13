import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import type { TemplateSummary } from '@app/shared/api/templates/template-summary';
import { Button } from '@app/shared/components/button/button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

type TemplatesState =
  | { readonly kind: 'loading' | 'error' }
  | { readonly kind: 'loaded'; readonly items: readonly TemplateSummary[] };

@Component({
  selector: 'app-image-generator',
  imports: [Button, ProgressBar, ReactiveFormsModule],
  templateUrl: './image-generator.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageGenerator {
  private readonly templateApi = inject(TemplateApi);
  private readonly imageApi = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);

  protected readonly templateId = new FormControl('', { nonNullable: true });
  protected readonly isGenerating = signal(false);
  protected readonly templates = signal<TemplatesState>({ kind: 'loading' });

  constructor() {
    this.loadTemplates();
  }

  private loadTemplates(): void {
    this.templateApi
      .getTemplates()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ items }) => this.templates.set({ kind: 'loaded', items }),
        error: () => {
          this.templates.set({ kind: 'error' });
          this.snackbar.openError('Could not load your templates.');
        },
      });
  }

  protected generateImage(): void {
    const templateId = this.templateId.value;
    if (!templateId || this.isGenerating()) return;

    this.isGenerating.set(true);
    this.imageApi
      .createImage(templateId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isGenerating.set(false)),
      )
      .subscribe({
        next: ({ id }) => {
          this.snackbar.openInfo('Image generated.');
          void this.router.navigate(['/images/preview'], { queryParams: { id } });
        },
        error: () =>
          this.snackbar.openError(
            'Image generation could not be confirmed. Check Images before trying again.',
          ),
      });
  }
}
