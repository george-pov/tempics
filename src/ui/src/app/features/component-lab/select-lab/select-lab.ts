import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FormControl } from '@angular/forms';
import { Select } from '@app/shared/components/select/select';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-select-lab',
  imports: [Select, LabExample, LabSection],
  templateUrl: './select-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SelectLab {
  protected readonly alignments = [
    { value: 'left', label: 'Left' },
    { value: 'center', label: 'Center' },
    { value: 'right', label: 'Right' },
  ];
  protected readonly alignmentControl = new FormControl('center', { nonNullable: true });
  protected readonly disabledControl = new FormControl(
    { value: 'left', disabled: true },
    { nonNullable: true },
  );
}
