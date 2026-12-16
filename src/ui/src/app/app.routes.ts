import { Routes } from '@angular/router';
import { AppLayout } from '@app/core/layout/app-layout';
import { signedInGuard, signedOutGuard } from '@app/core/auth/auth-guard';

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
        loadComponent: () =>
          import('@app/features/landing/landing-page').then((m) => m.LandingPage),
      },
      {
        path: 'component-lab',
        title: 'Component Lab | Tempics',
        loadComponent: () =>
          import('@app/features/component-lab/component-lab-page').then((m) => m.ComponentLabPage),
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
            loadComponent: () =>
              import('@app/features/images/image-list/image-list-page').then(
                (m) => m.ImageListPage,
              ),
          },
          {
            path: 'generate',
            title: 'Generate image | Tempics',
            data: { breadcrumb: 'Generate image' },
            loadComponent: () =>
              import('@app/features/images/image-generator/image-generator-page').then(
                (m) => m.ImageGeneratorPage,
              ),
          },
          {
            path: 'preview',
            title: 'Image preview | Tempics',
            data: { breadcrumb: 'Image preview' },
            loadComponent: () =>
              import('@app/features/images/image-viewer/image-viewer-page').then(
                (m) => m.ImageViewerPage,
              ),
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
            loadComponent: () =>
              import('@app/features/templates/template-list/template-list-page').then(
                (m) => m.TemplateListPage,
              ),
          },
          {
            path: 'new',
            title: 'Create Template | Tempics',
            data: { breadcrumb: 'Create template' },
            loadComponent: () =>
              import('@app/features/templates/template-editor/template-editor-page').then(
                (m) => m.TemplateEditorPage,
              ),
          },
          {
            path: ':id/edit',
            title: 'Edit Template | Tempics',
            data: { breadcrumb: 'Edit template' },
            loadComponent: () =>
              import('@app/features/templates/template-editor/template-editor-page').then(
                (m) => m.TemplateEditorPage,
              ),
          },
        ],
      },
      {
        path: 'assets',
        data: { breadcrumb: 'Assets' },
        canActivateChild: [signedInGuard],
        children: [
          {
            path: '',
            pathMatch: 'full',
            title: 'Assets | Tempics',
            loadComponent: () =>
              import('@app/features/assets/asset-list/asset-list-page').then(
                (m) => m.AssetListPage,
              ),
          },
          {
            path: 'preview',
            title: 'Asset preview | Tempics',
            data: { breadcrumb: 'Asset preview' },
            loadComponent: () =>
              import('@app/features/assets/asset-viewer/asset-viewer-page').then(
                (m) => m.AssetViewerPage,
              ),
          },
          {
            path: 'new',
            title: 'Add Asset | Tempics',
            data: { breadcrumb: 'Add Asset' },
            loadComponent: () =>
              import('@app/features/assets/asset-editor/asset-editor-page').then(
                (m) => m.AssetEditorPage,
              ),
          },
        ],
      },
    ],
  },
];
