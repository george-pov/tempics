import { Routes } from '@angular/router';
import { AppLayout } from './layout/app-layout/app-layout';
import { signedInGuard, signedOutGuard } from './shared/auth/auth-guard';

export const routes: Routes = [
  {
    path: '',
    component: AppLayout,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'images' },
      {
        path: 'sign-in',
        title: 'Sign in | Tempics',
        canActivate: [signedOutGuard],
        loadComponent: () => import('./pages/home/home').then((m) => m.Home),
      },
      {
        path: 'component-lab',
        title: 'Component Lab | Tempics',
        loadComponent: () =>
          import('./pages/component-lab/component-lab').then((m) => m.ComponentLab),
      },
      {
        path: 'images/generate',
        title: 'Generate image | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () =>
          import('./pages/image-generator/image-generator').then((m) => m.ImageGenerator),
      },
      {
        path: 'images/preview',
        title: 'Image preview | Tempics',
        canActivate: [signedInGuard],
        loadComponent: () =>
          import('./pages/image-preview/image-preview').then((m) => m.ImagePreview),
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
