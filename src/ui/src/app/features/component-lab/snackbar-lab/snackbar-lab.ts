import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Button } from '@app/shared/components/button/button';
import { SnackbarService } from '@app/shared/components/snackbar/snackbar-service';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-snackbar-lab',
  imports: [Button, LabExample, LabSection],
  templateUrl: './snackbar-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SnackbarLab {
  protected readonly snackbar = inject(SnackbarService);
}
