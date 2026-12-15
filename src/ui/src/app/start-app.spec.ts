import { bootstrapApplication } from '@angular/platform-browser';
import { RUNTIME_CONFIG } from '@app/core/config/config-token';
import { startApp } from './start-app';
import { CONFIG_FIXTURE } from '@app/core/config/config-fixture';

vi.mock('@angular/platform-browser', async (original) => ({
  ...(await original<typeof import('@angular/platform-browser')>()),
  bootstrapApplication: vi.fn(),
}));

describe('startApp', () => {
  const fixture = CONFIG_FIXTURE;

  beforeEach(() => {
    document.body.innerHTML =
      '<app-root><p id="startup-status" role="status">Loading...</p><button id="startup-reload" hidden>Reload</button></app-root>';
    vi.mocked(bootstrapApplication).mockReset();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    document.body.replaceChildren();
  });

  it('waits for configuration before bootstrapping', async () => {
    let resolve: (response: Response) => void;
    vi.stubGlobal(
      'fetch',
      vi.fn(
        () =>
          new Promise<Response>((done) => {
            resolve = done;
          }),
      ),
    );
    const pending = startApp();
    expect(bootstrapApplication).not.toHaveBeenCalled();
    resolve!(Response.json(fixture));
    await pending;
    expect(bootstrapApplication).toHaveBeenCalledOnce();
    const providers = vi.mocked(bootstrapApplication).mock.calls[0]?.[1]?.providers;
    expect(providers).toContainEqual({ provide: RUNTIME_CONFIG, useValue: fixture });
  });

  it('blocks startup and offers a safe reload when configuration fails', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response('private', { status: 404 })));
    const reload = vi.fn();
    await startApp(reload);
    expect(bootstrapApplication).not.toHaveBeenCalled();
    expect(document.querySelector('[role=status]')?.textContent).toMatch(/unable to start/i);
    const button = document.querySelector<HTMLButtonElement>('#startup-reload')!;
    expect(button.hidden).toBe(false);
    expect(document.body.textContent).not.toContain('private');
    button.click();
    expect(reload).toHaveBeenCalledOnce();
  });

  it('recreates accessible recovery if bootstrap removed the loading markup', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(Response.json(fixture)));
    vi.mocked(bootstrapApplication).mockImplementation(async () => {
      document.querySelector('app-root')!.replaceChildren();
      throw new Error('private bootstrap details');
    });
    const reload = vi.fn();
    await startApp(reload);
    expect(document.querySelector('[role=status]')?.textContent).toContain('Unable to start');
    expect(document.querySelector<HTMLButtonElement>('#startup-reload')?.hidden).toBe(false);
  });
});
