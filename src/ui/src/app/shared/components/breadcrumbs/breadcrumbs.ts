import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

export interface BreadcrumbLink {
  readonly label: string;
  readonly route: string;
}

@Component({
  selector: 'app-breadcrumbs',
  imports: [RouterLink],
  templateUrl: './breadcrumbs.html',
  styleUrl: './breadcrumbs.scss',
})
export class Breadcrumbs {
  readonly links = input.required<readonly BreadcrumbLink[]>();
  readonly current = input.required<string>();
}
