import { TestbedHarnessEnvironment } from '@angular/cdk/testing/testbed';
import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { MatSelectHarness } from '@angular/material/select/testing';
import { Select } from './select';

describe('Select', () => {
  async function setup() {
    const fixture = TestBed.createComponent(Select<string>);
    const control = new FormControl('s', { nonNullable: true });
    fixture.componentRef.setInput('control', control);
    fixture.componentRef.setInput('label', 'Size');
    fixture.componentRef.setInput('options', [
      { value: 's', label: 'Small' },
      { value: 'l', label: 'Large' },
    ]);
    const select = await TestbedHarnessEnvironment.loader(fixture).getHarness(MatSelectHarness);
    return { control, select };
  }

  it('associates the visible label with the select', async () => {
    const { select } = await setup();
    const labelId = await (await select.host()).getAttribute('aria-labelledby');
    expect(document.getElementById(labelId!)?.textContent).toContain('Size');
  });

  it('displays labels and keeps the selected value in sync with the control', async () => {
    const { control, select } = await setup();
    expect(await select.getValueText()).toBe('Small');
    await select.clickOptions({ text: 'Large' });
    expect(control.value).toBe('l');
    control.setValue('s');
    expect(await select.getValueText()).toBe('Small');
  });

  it('follows the disabled state of the control', async () => {
    const { control, select } = await setup();
    control.disable();
    expect(await select.isDisabled()).toBe(true);
    control.enable();
    expect(await select.isDisabled()).toBe(false);
  });
});
