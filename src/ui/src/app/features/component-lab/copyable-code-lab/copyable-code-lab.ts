import { ChangeDetectionStrategy, Component } from '@angular/core';
import { CopyableCode } from '@app/shared/components/copyable-code/copyable-code';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-copyable-code-lab',
  imports: [CopyableCode, LabExample, LabSection],
  templateUrl: './copyable-code-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CopyableCodeLab {}
