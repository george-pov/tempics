import type { ParameterType } from './parameter-type';

export interface UpdateParameterRequest {
  readonly name: string;
  readonly parameterType?: ParameterType;
}
