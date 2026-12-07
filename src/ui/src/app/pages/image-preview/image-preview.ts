import { ChangeDetectionStrategy, Component, DestroyRef, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { catchError, distinctUntilChanged, map, of, startWith, switchMap } from 'rxjs';
import { ImageApi } from '../../shared/api/images/image-api';
import { Alert } from '../../shared/components/alert/alert';
import { Button } from '../../shared/components/button/button';
import { ButtonLink } from '../../shared/components/button-link/button-link';
import { ProgressBar } from '../../shared/components/progress-bar/progress-bar';

@Component({
  selector: 'app-image-preview',
  imports: [Alert, Button, ButtonLink, ProgressBar],
  templateUrl: './image-preview.html',
  styleUrl: './image-preview.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImagePreview {
  private readonly api = inject(ImageApi);
  private objectUrl: string | undefined;

  protected readonly state = toSignal(
    inject(ActivatedRoute).queryParamMap.pipe(
      map((params) => params.get('id')),
      distinctUntilChanged(),
      switchMap((id) => {
        this.releaseImage();
        if (!id) return of({ kind: 'error' as const });

        return this.api.getImage(id).pipe(
          map(({ blob, filename }) => {
            this.objectUrl = URL.createObjectURL(blob);
            return { kind: 'ready' as const, url: this.objectUrl, filename };
          }),
          catchError(() => of({ kind: 'error' as const })),
          startWith({ kind: 'loading' as const }),
        );
      }),
    ),
    { initialValue: { kind: 'loading' as const } },
  );

  constructor() {
    inject(DestroyRef).onDestroy(() => this.releaseImage());
  }

  protected downloadImage(url: string, filename: string): void {
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    link.click();
  }

  private releaseImage(): void {
    if (!this.objectUrl) return;

    URL.revokeObjectURL(this.objectUrl);
    this.objectUrl = undefined;
  }
}
