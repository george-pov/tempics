import type { ActionState } from '@app/shared/models/action-state';
import type { ParameterValueRow } from './parameter-value-row';

export type ParameterValuesState =
  | { readonly state: ActionState.Loading | ActionState.Error }
  | { readonly state: ActionState.Ready; readonly rows: readonly ParameterValueRow[] };
