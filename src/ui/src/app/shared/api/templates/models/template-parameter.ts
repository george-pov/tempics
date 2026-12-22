import type { ParameterType } from './parameter-type';

export interface TemplateParameter {
  readonly name: string;
  readonly parameterType: ParameterType;
}
