import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import type { SelectOption } from './select-option';

@Component({
  selector: 'app-select',
  imports: [ReactiveFormsModule, MatFormFieldModule, MatSelectModule],
  templateUrl: './select.html',
  styleUrl: './select.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Select<Value> {
  readonly control = input.required<FormControl<Value>>();
  readonly label = input.required<string>();
  readonly options = input.required<readonly SelectOption<Value>[]>();
}
