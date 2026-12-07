import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, of, startWith } from 'rxjs';
import { ImageApi } from '../../shared/api/images/image-api';
import { Alert } from '../../shared/components/alert/alert';
import { ButtonLink } from '../../shared/components/button-link/button-link';
import { ProgressBar } from '../../shared/components/progress-bar/progress-bar';

@Component({
  selector: 'app-images',
  imports: [Alert, ButtonLink, DatePipe, ProgressBar, RouterLink],
  templateUrl: './images.html',
  styleUrl: './images.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Images {
  protected readonly state = toSignal(
    inject(ImageApi)
      .listImages()
      .pipe(
        map(({ items }) => ({ kind: 'loaded' as const, items })),
        catchError(() => of({ kind: 'error' as const })),
        startWith({ kind: 'loading' as const }),
      ),
    { requireSync: true },
  );
}
