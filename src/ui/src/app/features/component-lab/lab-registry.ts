import type { ComponentLabItem } from './models/component-lab-item';
import { ButtonLab } from '@app/features/component-lab/button-lab/button-lab';
import { ButtonLinkLab } from '@app/features/component-lab/button-link-lab/button-link-lab';
import { BreadcrumbsLab } from '@app/features/component-lab/breadcrumbs-lab/breadcrumbs-lab';
import { CollapsiblePanelLab } from '@app/features/component-lab/collapsible-panel-lab/collapsible-panel-lab';
import { CopyableCodeLab } from '@app/features/component-lab/copyable-code-lab/copyable-code-lab';
import { DataTableLab } from '@app/features/component-lab/data-table-lab/data-table-lab';
import { FilePickerLab } from '@app/features/component-lab/file-picker-lab/file-picker-lab';
import { IconLab } from '@app/features/component-lab/icon-lab/icon-lab';
import { TooltipIconLab } from '@app/features/component-lab/tooltip-icon-lab/tooltip-icon-lab';
import { TextFieldLab } from '@app/features/component-lab/text-field-lab/text-field-lab';
import { SelectLab } from '@app/features/component-lab/select-lab/select-lab';
import { ProgressBarLab } from '@app/features/component-lab/progress-bar-lab/progress-bar-lab';
import { DialogLab } from '@app/features/component-lab/dialog-lab/dialog-lab';
import { SnackbarLab } from '@app/features/component-lab/snackbar-lab/snackbar-lab';

export const LAB_ITEMS: readonly [ComponentLabItem, ...ComponentLabItem[]] = [
  { label: 'Button', component: ButtonLab },
  { label: 'Button Link', component: ButtonLinkLab },
  { label: 'Breadcrumbs', component: BreadcrumbsLab },
  { label: 'Collapsible Panel', component: CollapsiblePanelLab },
  { label: 'Copyable Code', component: CopyableCodeLab },
  { label: 'Data Table', component: DataTableLab },
  { label: 'File Picker', component: FilePickerLab },
  { label: 'Icon', component: IconLab },
  { label: 'Tooltip Icon', component: TooltipIconLab },
  { label: 'Text Field', component: TextFieldLab },
  { label: 'Select', component: SelectLab },
  { label: 'Progress Bar', component: ProgressBarLab },
  { label: 'Dialog', component: DialogLab },
  { label: 'Snackbar', component: SnackbarLab },
];
