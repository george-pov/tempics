import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { tap } from 'rxjs';
import { TemplateApi } from '@app/shared/api/templates/template-api';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { DataTable } from '@app/shared/components/data-table/data-table';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { COMMON_MESSAGES } from '@app/shared/common-messages';

@Component({
  selector: 'app-template-list-page',
  imports: [ButtonLink, DataTable, ProgressBar, RouterLink],
  templateUrl: './template-list-page.html',
  styleUrl: './template-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TemplateListPage {
  private readonly api = inject(TemplateApi);
  private readonly snackbar = inject(SnackbarService);

  protected readonly messages = COMMON_MESSAGES;
  protected readonly templates = rxResource({
    stream: () =>
      this.api
        .getTemplates()
        .pipe(tap({ error: () => this.snackbar.openError(this.messages.loadError) })),
  });
}
