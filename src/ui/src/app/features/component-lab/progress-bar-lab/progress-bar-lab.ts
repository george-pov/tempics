import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-progress-bar-lab',
  imports: [ProgressBar, LabExample, LabSection],
  templateUrl: './progress-bar-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ProgressBarLab {}
