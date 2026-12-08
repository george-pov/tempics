import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Button } from '@app/shared/components/button/button';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';

@Component({
  selector: 'app-snackbar-lab',
  imports: [Button, LabExample, LabPage],
  templateUrl: './snackbar-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SnackbarLab {
  protected readonly snackbar = inject(SnackbarService);
}
