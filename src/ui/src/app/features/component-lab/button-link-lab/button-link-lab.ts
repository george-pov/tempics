import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ButtonLink } from '@app/shared/components/button-link/button-link';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-button-link-lab',
  imports: [ButtonLink, LabExample, LabSection],
  templateUrl: './button-link-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ButtonLinkLab {}
