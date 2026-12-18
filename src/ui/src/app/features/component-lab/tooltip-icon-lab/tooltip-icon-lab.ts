import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TooltipIcon } from '@app/shared/components/tooltip-icon/tooltip-icon';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-tooltip-icon-lab',
  imports: [TooltipIcon, LabExample, LabSection],
  templateUrl: './tooltip-icon-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TooltipIconLab {}
