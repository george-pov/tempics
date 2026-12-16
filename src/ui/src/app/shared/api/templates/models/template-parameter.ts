import type { ParameterType } from './parameter-type';

export interface TemplateParameter {
  readonly id: string;
  readonly name: string;
  readonly parameterType: ParameterType;
}
