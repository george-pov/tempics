import { vi } from 'vitest';

export function waitForDialog(): Promise<Element> {
  return vi.waitFor(
    () => {
      const dialog = document.querySelector('[role="dialog"]');
      if (!dialog) throw new Error('Missing dialog');
      return dialog;
    },
    { timeout: 3000 },
  );
}
