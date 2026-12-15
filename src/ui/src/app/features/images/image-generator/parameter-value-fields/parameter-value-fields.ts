import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { ProgressBar } from '@app/shared/components/progress-bar/progress-bar';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import { ActionState } from '@app/shared/models/action-state';
import type { ParameterValuesState } from '@app/features/images/models/parameter-values-state';

@Component({
  selector: 'app-parameter-value-fields',
  imports: [ProgressBar, ReactiveFormsModule],
  templateUrl: './parameter-value-fields.html',
  styleUrl: './parameter-value-fields.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ParameterValueFields {
  readonly fields = input.required<ParameterValuesState>();
  protected readonly states = ActionState;
  protected readonly messages = COMMON_MESSAGES;
}
