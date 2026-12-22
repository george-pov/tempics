import {
  booleanAttribute,
  ChangeDetectionStrategy,
  Component,
  computed,
  input,
} from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { startWith, switchMap } from 'rxjs';
import { TooltipIcon } from '@app/shared/components/tooltip-icon/tooltip-icon';

@Component({
  selector: 'app-text-field',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatInputModule, TooltipIcon],
  templateUrl: './text-field.html',
  styleUrl: './text-field.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TextField {
  private static fieldIdCounter = 0;

  readonly control = input.required<FormControl<string>>();
  readonly label = input.required<string>();
  readonly multiline = input(false, { transform: booleanAttribute });
  readonly hint = input('');
  readonly tooltip = input('');
  readonly error = input('');
  readonly showCharacterCount = input(false, { transform: booleanAttribute });
  readonly maxLength = input<number>();
  readonly monospace = input(false, { transform: booleanAttribute });

  protected readonly errorMatcher = { isErrorState: () => !!this.error() };
  protected readonly fieldId = `app-text-field-${++TextField.fieldIdCounter}`;
  protected readonly descriptionId = `${this.fieldId}-description`;
  private readonly controlValue = toSignal(
    toObservable(this.control).pipe(
      switchMap((control) => control.valueChanges.pipe(startWith(control.value))),
    ),
    { initialValue: '' },
  );
  protected readonly characterCount = computed(() => {
    const maxLength = this.maxLength();
    if (maxLength === undefined) {
      throw new Error('TextField requires maxLength when showCharacterCount is true.');
    }
    return `${this.controlValue().length} / ${maxLength}`;
  });
}
