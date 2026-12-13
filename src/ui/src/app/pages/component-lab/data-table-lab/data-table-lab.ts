import { Component } from '@angular/core';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';
import { DataTable } from '@app/shared/components/data-table/data-table';

@Component({
  selector: 'app-data-table-lab',
  imports: [DataTable, LabExample, LabPage],
  templateUrl: './data-table-lab.html',
})
export class DataTableLab {
  protected readonly columns = [
    { key: 'name', header: 'Template name' },
    { key: 'layout', header: 'Image layout' },
  ] as const;

  protected readonly rows = [
    { name: 'Event invitation', layout: 'Landscape' },
    { name: 'Profile card', layout: 'Square' },
  ];
}
