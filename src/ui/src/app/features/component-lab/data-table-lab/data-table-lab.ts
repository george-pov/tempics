import { Component } from '@angular/core';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';
import { DataTable } from '@app/shared/components/data-table/data-table';

@Component({
  selector: 'app-data-table-lab',
  imports: [DataTable, LabExample, LabSection],
  templateUrl: './data-table-lab.html',
})
export class DataTableLab {
  protected readonly columns = [
    { key: 'name', header: 'Template name' },
    { key: 'layout', header: 'Image layout' },
  ] as const;

  protected readonly rows = Array.from({ length: 52 }, (_, index) => ({
    name: `Event invitation ${index + 1}`,
    layout: index % 2 === 0 ? 'Landscape' : 'Square',
  }));
}
