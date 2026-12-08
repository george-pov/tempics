import { Component } from '@angular/core';
import { Breadcrumbs } from '@app/shared/components/breadcrumbs/breadcrumbs';
import { LabExample } from '@app/pages/component-lab/shared/lab-example/lab-example';
import { LabPage } from '@app/pages/component-lab/shared/lab-page/lab-page';

@Component({
  selector: 'app-breadcrumbs-lab',
  imports: [Breadcrumbs, LabExample, LabPage],
  templateUrl: './breadcrumbs-lab.html',
})
export class BreadcrumbsLab {
  protected readonly links = [
    { label: 'Home', route: '/' },
    { label: 'Component Lab', route: '/component-lab' },
  ];
}
