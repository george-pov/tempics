import { ChangeDetectionStrategy, Component } from '@angular/core';
import { FilePicker } from '@app/shared/components/file-picker/file-picker';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-file-picker-lab',
  imports: [FilePicker, LabExample, LabSection],
  templateUrl: './file-picker-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilePickerLab {}
