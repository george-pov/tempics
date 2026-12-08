import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';

@Component({
  selector: 'app-progress-bar-lab',
  imports: [ProgressBar, LabExample, LabPage],
  templateUrl: './progress-bar-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProgressBarLab {}
