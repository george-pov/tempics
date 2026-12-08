import { ChangeDetectionStrategy, Component, ElementRef, inject, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import {
  IsActiveMatchOptions,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter, map, startWith } from 'rxjs';
import { Breadcrumbs } from '@app/shared/components/breadcrumbs/breadcrumbs';
import { Button } from '@app/shared/components/button/button';
import { AuthSession } from '@app/shared/auth/auth-session';
import { readBreadcrumbs } from './read-breadcrumbs';

@Component({
  selector: 'app-layout',
  imports: [Breadcrumbs, Button, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app-layout.html',
  styleUrl: './app-layout.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AppLayout {
  private readonly router = inject(Router);
  protected readonly session = inject(AuthSession);
  private readonly content = viewChild.required<ElementRef<HTMLElement>>('content');
  private hasPage = false;

  protected readonly breadcrumbs = toSignal(
    this.router.events.pipe(
      filter((event) => event instanceof NavigationEnd),
      startWith(null),
      map(() => readBreadcrumbs(this.router.routerState.snapshot.root)),
    ),
  );

  protected readonly activeMatch: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    matrixParams: 'ignored',
    fragment: 'ignored',
  };

  protected readonly sectionActiveMatch: IsActiveMatchOptions = {
    ...this.activeMatch,
    paths: 'subset',
  };

  protected readonly navItems: ReadonlyArray<{
    readonly label: string;
    readonly link: string;
    readonly activeMatch?: IsActiveMatchOptions;
  }> = [
    { label: 'Images', link: '/images', activeMatch: this.sectionActiveMatch },
    { label: 'Templates', link: '/templates', activeMatch: this.sectionActiveMatch },
  ];

  protected skipToContent(event: Event): void {
    event.preventDefault();
    this.content().nativeElement.focus();
  }

  protected signOut(): void {
    void this.session.signOut();
  }

  protected pageActivated(): void {
    // Preserve initial browser focus; move it into the new page on later navigation.
    if (this.hasPage) {
      this.content().nativeElement.focus();
    }
    this.hasPage = true;
  }
}
