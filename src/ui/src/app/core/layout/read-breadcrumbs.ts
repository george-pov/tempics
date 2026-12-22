import type { ActivatedRouteSnapshot, UrlSegment } from '@angular/router';
import { type BreadcrumbLink } from '@app/shared/components/breadcrumbs/breadcrumbs';

export function readBreadcrumbs(root: ActivatedRouteSnapshot) {
  const links: BreadcrumbLink[] = [];
  const segments: UrlSegment[] = [];
  let route: ActivatedRouteSnapshot | null = root;

  // Walk from the root to the active page,
  // accumulating URL segments for each breadcrumb link
  while (route) {
    segments.push(...route.url);

    const label = readBreadcrumbLabel(route);
    if (label) {
      links.push({ label, route: `/${segments.join('/')}` });
    }

    route = route.firstChild;
  }

  const current = links.pop();
  if (!current || links.length === 0) return undefined;

  return { links, current: current.label };
}

function readBreadcrumbLabel(route: ActivatedRouteSnapshot): string | undefined {
  const label = route.routeConfig?.data?.['breadcrumb'];
  return typeof label === 'string' ? label : undefined;
}
