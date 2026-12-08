import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { catchError, finalize, map, of, startWith } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import { Button } from '@app/shared/components/button/button';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

@Component({
  selector: 'app-image-generator',
  imports: [Button, ProgressBar, ReactiveFormsModule],
  templateUrl: './image-generator.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageGenerator {
  private readonly snackbar = inject(SnackbarService);
  private readonly router = inject(Router);

  private readonly imageApi = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly templateId = new FormControl('', { nonNullable: true });
  protected readonly isGenerating = signal(false);
  protected readonly templates = toSignal(
    inject(TemplateApi)
      .listTemplates()
      .pipe(
        map(({ items }) => ({ kind: 'loaded' as const, items })),
        catchError(() => {
          this.snackbar.openError('Could not load your templates.');
          return of({ kind: 'error' as const });
        }),
        startWith({ kind: 'loading' as const }),
      ),
    { requireSync: true },
  );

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
