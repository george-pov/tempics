import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { catchError, map, of, startWith } from 'rxjs';
import { ImageApi } from '../../shared/api/images/image-api';
import { TemplateApi } from '../../shared/api/templates/template-api';
import { Alert } from '../../shared/components/alert/alert';
import { Button } from '../../shared/components/button/button';
import { ProgressBar } from '../../shared/components/progress-bar/progress-bar';

type GenerationState = 'idle' | 'generating' | 'success' | 'error';

@Component({
  selector: 'app-image-generator',
  imports: [Alert, Button, ProgressBar, ReactiveFormsModule],
  templateUrl: './image-generator.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageGenerator {
  private readonly imageApi = inject(ImageApi);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly templateId = new FormControl('', { nonNullable: true });
  protected readonly generation = signal<GenerationState>('idle');
  protected readonly templates = toSignal(
    inject(TemplateApi)
      .listTemplates()
      .pipe(
        map(({ items }) => ({ kind: 'loaded' as const, items })),
        catchError(() => of({ kind: 'error' as const })),
        startWith({ kind: 'loading' as const }),
      ),
    { requireSync: true },
  );

  protected generateImage(): void {
    const templateId = this.templateId.value;
    if (!templateId || this.generation() === 'generating') return;

    this.generation.set('generating');
    this.imageApi
      .createImage(templateId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => this.generation.set('success'),
        error: () => this.generation.set('error'),
      });
  }
}
