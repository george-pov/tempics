import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthSession } from '../../shared/auth/auth-session';
import { Button } from '../../shared/components/button/button';

@Component({
  selector: 'app-home',
  imports: [Button],
  templateUrl: './home.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Home {
  protected readonly session = inject(AuthSession);

  protected signIn(): void {
    void this.session.signIn();
  }
}
