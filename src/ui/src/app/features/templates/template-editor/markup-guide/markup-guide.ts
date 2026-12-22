import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-markup-guide',
  templateUrl: './markup-guide.html',
  styleUrl: './markup-guide.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class MarkupGuide {}
