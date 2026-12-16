import type { ParameterType } from './parameter-type';

export interface CreateParameterRequest {
  readonly name: string;
  readonly parameterType: ParameterType;
}
