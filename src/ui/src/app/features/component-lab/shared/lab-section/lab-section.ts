import { ChangeDetectionStrategy, Component, input } from '@angular/core';

@Component({
  selector: 'app-lab-section',
  templateUrl: './lab-section.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LabSection {
  readonly titleId = input.required<string>();
  readonly title = input.required<string>();
}
