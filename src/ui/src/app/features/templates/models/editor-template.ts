import type { TemplateDetail } from '@app/shared/api/templates/models/template-detail';
import type { TemplateDraft } from './template-draft';

export type EditorTemplate = TemplateDetail | (TemplateDraft & { readonly id: null });
