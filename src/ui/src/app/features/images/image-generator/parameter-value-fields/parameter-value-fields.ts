import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ASSET_IMAGE_TYPES } from '@app/shared/api/image-formats';
import { FilePicker } from '@app/shared/components/file-picker/file-picker';
import { TextField } from '@app/shared/components/text-field/text-field';
import { COMMON_MESSAGES } from '@app/shared/common-messages';
import {
  MAX_TEXT_VALUE_LENGTH,
  type ParameterValueRow,
} from '@app/features/images/models/parameter-value-row';

@Component({
  selector: 'app-parameter-value-fields',
  imports: [FilePicker, TextField],
  templateUrl: './parameter-value-fields.html',
  styleUrl: './parameter-value-fields.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ParameterValueFields {
  readonly rows = input.required<readonly ParameterValueRow[]>();
  protected readonly maxLength = MAX_TEXT_VALUE_LENGTH;
  protected readonly imageTypes = ASSET_IMAGE_TYPES;
  protected readonly messages = COMMON_MESSAGES;
}
