import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { MatTooltip } from '@angular/material/tooltip';
import { Icon } from '@app/shared/components/icon/icon';

@Component({
  selector: 'app-tooltip-icon',
  imports: [Icon, MatTooltip],
  templateUrl: './tooltip-icon.html',
  styleUrl: './tooltip-icon.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TooltipIcon {
  readonly label = input.required<string>();
  readonly text = input.required<string>();
}
