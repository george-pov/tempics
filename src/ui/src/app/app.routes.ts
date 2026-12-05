import { Routes } from '@angular/router';
import { AppLayout } from './layout/app-layout/app-layout';
import { signedInGuard } from './shared/auth/auth-guard';

export const routes: Routes = [
  {
    path: '',
    component: AppLayout,
    children: [
      {
        path: 'component-lab',
        title: 'Component Lab | Tempics',
        loadComponent: () =>
          import('./pages/component-lab/component-lab').then((m) => m.ComponentLab),
      },
      {
        path: '',
        pathMatch: 'full',
        title: 'Home | Tempics',
        loadComponent: () => import('./pages/home/home').then((m) => m.Home),
      },
      {
        path: 'image-generator',
        title: 'Image Generator | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () =>
          import('./pages/image-generator/image-generator').then((m) => m.ImageGenerator),
      },
      {
        path: 'images',
        title: 'Images | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () => import('./pages/images/images').then((m) => m.Images),
      },
      {
        path: 'templates/new',
        title: 'Create Template | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () =>
          import('./pages/template-editor/template-editor').then((m) => m.TemplateEditor),
      },
      {
        path: 'templates/:id/edit',
        title: 'Edit Template | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () =>
          import('./pages/template-editor/template-editor').then((m) => m.TemplateEditor),
      },
      {
        path: 'templates',
        title: 'Templates | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () => import('./pages/templates/templates').then((m) => m.Templates),
      },
    ],
  },
];
