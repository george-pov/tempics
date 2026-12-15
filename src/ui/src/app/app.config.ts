import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';

import { routes } from './app.routes';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import type { RuntimeConfig } from '@app/core/config/runtime-config';
import { AuthSession } from '@app/core/auth/auth-session';
import { bearerInterceptor } from '@app/core/auth/bearer-interceptor';

export function createAppConfig(config: RuntimeConfig): ApplicationConfig {
  return {
    providers: [
      provideBrowserGlobalErrorListeners(),
      provideRouter(routes),
      provideHttpClient(withInterceptors([bearerInterceptor])),
      { provide: RUNTIME_CONFIG, useValue: config },
      provideAppInitializer(() => inject(AuthSession).initialize()),
    ],
  };
}
