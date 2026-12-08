import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

@Component({
  selector: 'app-images',
  imports: [ButtonLink, DatePipe, ProgressBar, RouterLink],
  templateUrl: './images.html',
  styleUrl: './images.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Images {
  private readonly snackbar = inject(SnackbarService);

  protected readonly state = toSignal(
    inject(ImageApi)
      .listImages()
      .pipe(
        map(({ items }) => ({ kind: 'loaded' as const, items })),
        catchError(() => {
          this.snackbar.openError('Could not load your images.');
          return of({ kind: 'error' as const });
        }),
        startWith({ kind: 'loading' as const }),
      ),
    { requireSync: true },
  );
}
