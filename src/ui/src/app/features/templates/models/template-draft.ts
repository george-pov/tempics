import type { TemplateDetail } from '@app/shared/api/templates/models/template-detail';

export type TemplateDraft = Pick<TemplateDetail, 'name' | 'template'>;
