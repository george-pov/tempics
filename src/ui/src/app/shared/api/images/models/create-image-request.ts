import type { ParameterValueRequest } from './parameter-value-request';

export interface CreateImageRequest {
  readonly templateId: string;
  readonly values: readonly ParameterValueRequest[];
}
