import type { WritableSignal } from '@angular/core';
import type { FormControl } from '@angular/forms';
import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';

export type ParameterValueRow = TemplateParameter &
  (
    | { readonly parameterType: 'text'; readonly control: FormControl<string> }
    | { readonly parameterType: 'image'; readonly file: WritableSignal<File | null> }
  );
