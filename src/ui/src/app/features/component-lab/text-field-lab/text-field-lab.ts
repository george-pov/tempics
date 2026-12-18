import { ChangeDetectionStrategy, Component, computed } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, Validators } from '@angular/forms';
import { TextField } from '@app/shared/components/text-field/text-field';
import { validateName } from '@app/shared/name-validator';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

const SAMPLE_MARKUP = `<Grid>
${Array.from({ length: 30 }, (_, index) => `  <TextBlock Text="Example line ${index + 1}" />`).join('\n')}
</Grid>`;

@Component({
  selector: 'app-text-field-lab',
  imports: [TextField, LabExample, LabSection],
  templateUrl: './text-field-lab.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextFieldLab {
  protected readonly emptyNameControl = new FormControl('', { nonNullable: true });
  protected readonly filledNameControl = new FormControl('Autumn illustration', {
    nonNullable: true,
  });
  protected readonly disabledNameControl = new FormControl(
    { value: 'Unavailable for editing', disabled: true },
    { nonNullable: true },
  );
  protected readonly requiredNameControl = new FormControl('', {
    nonNullable: true,
    validators: [Validators.required],
  });
  protected readonly markupControl = new FormControl(SAMPLE_MARKUP, { nonNullable: true });
  protected readonly nameControl = new FormControl('Event invitation', { nonNullable: true });

  private readonly nameValue = toSignal(this.nameControl.valueChanges, {
    initialValue: this.nameControl.value,
  });
  protected readonly name = computed(() => validateName(this.nameValue(), { allowSpaces: true }));

  private readonly requiredNameStatus = toSignal(this.requiredNameControl.statusChanges, {
    initialValue: this.requiredNameControl.status,
  });
  protected readonly requiredNameError = computed(() =>
    this.requiredNameStatus() === 'INVALID' ? 'Enter a name.' : '',
  );
}
