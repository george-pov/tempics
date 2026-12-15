import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Icon } from '@app/shared/components/icon/icon';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-icon-lab',
  imports: [Icon, LabExample, LabSection],
  templateUrl: './icon-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IconLab {}
