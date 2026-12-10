import { Component, input } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { Icon, type IconName } from '@app/shared/components/icon/icon';

@Component({
  selector: 'app-icon-button',
  imports: [Icon, MatIconButton],
  templateUrl: './icon-button.html',
})
export class IconButton {
  readonly icon = input.required<IconName>();
  readonly label = input.required<string>();
  readonly disabled = input(false);
}
