import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import { ImageApi } from '@app/shared/api/images/image-api';
import type { ImageSummary } from '@app/shared/api/images/models/image-summary';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DataTable } from '@app/shared/components/data-table/data-table';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { COMMON_MESSAGES } from '@app/shared/common-messages';

@Component({
  selector: 'app-image-list-page',
  imports: [ButtonLink, DataTable, DatePipe, ProgressBar, RouterLink],
  templateUrl: './image-list-page.html',
  styleUrl: './image-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ImageListPage {
  private readonly api = inject(ImageApi);
  private readonly snackbar = inject(SnackbarService);

  protected readonly messages = COMMON_MESSAGES;
  protected readonly createdTime = (image: ImageSummary) => Date.parse(image.createdUtc);

  protected readonly images = rxResource({
    stream: () =>
      this.api
        .getImages()
        .pipe(tap({ error: () => this.snackbar.openError(this.messages.loadError) })),
  });
}
