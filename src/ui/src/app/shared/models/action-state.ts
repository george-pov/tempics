export enum ActionState {
  Loading = 'loading',
  Ready = 'ready',
  Error = 'error',
  Confirming = 'confirming',
  Deleting = 'deleting',
}

export type DeleteState = ActionState.Confirming | ActionState.Deleting;
