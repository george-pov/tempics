import type { TemplateParameter } from '@app/shared/api/templates/models/template-parameter';

export interface ParameterNameDialogData {
  readonly title: string;
  readonly templateId: string;
  readonly parameter?: TemplateParameter;
}
