import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import { AssetApi } from '@app/shared/api/assets/asset-api';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DataTable } from '@app/shared/components/data-table/data-table';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';

@Component({
  selector: 'app-asset-list-page',
  imports: [ButtonLink, DataTable, ProgressBar, RouterLink],
  templateUrl: './asset-list-page.html',
  styleUrl: './asset-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AssetListPage {
  private readonly api = inject(AssetApi);
  private readonly snackbar = inject(SnackbarService);

  protected readonly messages = COMMON_MESSAGES;
  protected readonly assets = rxResource({
    stream: () =>
      this.api
        .getAssets()
        .pipe(tap({ error: () => this.snackbar.openError(this.messages.loadError) })),
  });
}
