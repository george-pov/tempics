import { Type } from '@angular/core';
import { ButtonLab } from '@app/pages/component-lab/button-lab/button-lab';
import { ButtonLinkLab } from '@app/pages/component-lab/button-link-lab/button-link-lab';
import { BreadcrumbsLab } from '@app/pages/component-lab/breadcrumbs-lab/breadcrumbs-lab';
import { DataTableLab } from '@app/pages/component-lab/data-table-lab/data-table-lab';
import { IconLab } from '@app/pages/component-lab/icon-lab/icon-lab';
import { InputLab } from '@app/pages/component-lab/input-lab/input-lab';
import { ProgressBarLab } from '@app/pages/component-lab/progress-bar-lab/progress-bar-lab';
import { DialogLab } from '@app/pages/component-lab/dialog-lab/dialog-lab';
import { SnackbarLab } from '@app/pages/component-lab/snackbar-lab/snackbar-lab';

export interface ComponentLabItem {
  readonly label: string;
  readonly component: Type<unknown>;
}

export const componentLabItems: readonly ComponentLabItem[] = [
  { label: 'Button', component: ButtonLab },
  { label: 'Button Link', component: ButtonLinkLab },
  { label: 'Breadcrumbs', component: BreadcrumbsLab },
  { label: 'Data Table', component: DataTableLab },
  { label: 'Icon', component: IconLab },
  { label: 'Input', component: InputLab },
  { label: 'Progress Bar', component: ProgressBarLab },
  { label: 'Dialog', component: DialogLab },
  { label: 'Snackbar', component: SnackbarLab },
];
