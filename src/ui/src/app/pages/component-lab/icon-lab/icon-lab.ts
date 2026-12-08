import { ChangeDetectionStrategy, Component } from '@angular/core';
import { Icon } from '@app/shared/components/icon/icon';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';

@Component({
  selector: 'app-icon-lab',
  imports: [Icon, LabExample, LabPage],
  templateUrl: './icon-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class IconLab {}
