import { ChangeDetectionStrategy, Component } from '@angular/core';
import { CollapsiblePanel } from '@app/shared/components/collapsible-panel/collapsible-panel';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-collapsible-panel-lab',
  imports: [CollapsiblePanel, LabExample, LabSection],
  templateUrl: './collapsible-panel-lab.html',
  styleUrl: './collapsible-panel-lab.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CollapsiblePanelLab {}
