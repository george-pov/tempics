import { NgComponentOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatMenuModule } from '@angular/material/menu';
import { LAB_ITEMS } from './lab-registry';
import type { ComponentLabItem } from './models/component-lab-item';

@Component({
  selector: 'app-component-lab-page',
  imports: [NgComponentOutlet, MatButtonModule, MatMenuModule],
  templateUrl: './component-lab-page.html',
  styleUrl: './component-lab-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComponentLabPage {
  protected readonly labItems = LAB_ITEMS;
  protected readonly selected = signal<ComponentLabItem>(LAB_ITEMS[0]);

  protected select(item: ComponentLabItem): void {
    this.selected.set(item);
  }
}
