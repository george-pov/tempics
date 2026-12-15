import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthSession } from '@app/core/auth/auth-session';
import { Button } from '@app/shared/components/button/button';

@Component({
  selector: 'app-landing-page',
  imports: [Button],
  templateUrl: './landing-page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingPage {
  protected readonly session = inject(AuthSession);

  protected signIn(): void {
    void this.session.signIn();
  }
}
