import { Component } from '@angular/core';
import { Breadcrumbs } from '@app/shared/components/breadcrumbs/breadcrumbs';
import { LabExample } from '@app/features/component-lab/shared/lab-example/lab-example';
import { LabSection } from '@app/features/component-lab/shared/lab-section/lab-section';

@Component({
  selector: 'app-breadcrumbs-lab',
  imports: [Breadcrumbs, LabExample, LabSection],
  templateUrl: './breadcrumbs-lab.html',
})
export class BreadcrumbsLab {
  protected readonly links = [
    { label: 'Home', route: '/' },
    { label: 'Component Lab', route: '/component-lab' },
  ];
}
