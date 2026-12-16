import { booleanAttribute, ChangeDetectionStrategy, Component, input, model } from '@angular/core';
import { Button } from '@app/shared/components/button/button';

@Component({
  selector: 'app-file-picker',
  imports: [Button],
  templateUrl: './file-picker.html',
  styleUrl: './file-picker.scss',
  host: { class: 'app-grid app-gap-2' },
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FilePicker {
  readonly label = input('File');
  readonly accept = input('');
  readonly disabled = input(false, { transform: booleanAttribute });
  readonly file = model<File | null>(null);
}
