import { Routes } from '@angular/router';
import { AppLayout } from '@app/layout/app-layout/app-layout';
import { signedInGuard, signedOutGuard } from '@app/shared/auth/auth-guard';

export const routes: Routes = [
  {
    path: '',
    component: AppLayout,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'images' },
      {
        path: 'sign-in',
        title: 'Sign in | Tempics',
        data: { breadcrumb: 'Sign in' },
        canActivate: [signedOutGuard],
        loadComponent: () => import('@app/pages/home/home').then((m) => m.Home),
      },
      {
        path: 'component-lab',
        title: 'Component Lab | Tempics',
        loadComponent: () =>
          import('@app/pages/component-lab/component-lab').then((m) => m.ComponentLab),
      },
      {
        path: 'images',
        data: { breadcrumb: 'Images' },
        canActivateChild: [signedInGuard],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Images | Tempics',
            loadComponent: () => import('@app/pages/images/images').then((m) => m.Images),
          },
          {
            path: 'generate',
            title: 'Generate image | Tempics',
            data: { breadcrumb: 'Generate image' },
            loadComponent: () =>
              import('@app/pages/image-generator/image-generator').then((m) => m.ImageGenerator),
          },
          {
            path: 'preview',
            title: 'Image preview | Tempics',
            data: { breadcrumb: 'Image preview' },
            loadComponent: () =>
              import('@app/pages/image-preview/image-preview').then((m) => m.ImagePreview),
          },
        ],
      },
      {
        path: 'templates',
        data: { breadcrumb: 'Templates' },
        canActivateChild: [signedInGuard],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Templates | Tempics',
            loadComponent: () => import('@app/pages/templates/templates').then((m) => m.Templates),
          },
          {
            path: 'new',
            title: 'Create Template | Tempics',
            data: { breadcrumb: 'Create template' },
            loadComponent: () =>
              import('@app/pages/template-editor/template-editor').then((m) => m.TemplateEditor),
          },
          {
            path: ':id/edit',
            title: 'Edit Template | Tempics',
            data: { breadcrumb: 'Edit template' },
            loadComponent: () =>
              import('@app/pages/template-editor/template-editor').then((m) => m.TemplateEditor),
          },
        ],
      },
    ],
  },
];
