import { validateConfig } from './validate-config';
import { CONFIG_FIXTURE } from './config-fixture';

describe('validateConfig', () => {
  it('uses the bridge for sign-in and the home page for sign-out with root URLs', () => {
    const home = 'http://localhost:4200/';
    const config = validateConfig({
      ...CONFIG_FIXTURE,
      auth: { ...CONFIG_FIXTURE.auth, redirectUri: home, postLogoutRedirectUri: home },
    });
    expect(config.auth.redirectUri).toBe('http://localhost:4200/redirect.html');
    expect(config.auth.postLogoutRedirectUri).toBe(home);
  });

  it('rejects obsolete Function key configuration', () => {
    expect(() =>
      validateConfig({
        ...CONFIG_FIXTURE,
        environment: 'dev',
        apiBaseUrl: 'https://dev.example.test/api',
        functionKey: 'fixture-key',
      }),
    ).toThrow('Invalid configuration shape');
  });

  it.each([
    ['local', 'http://localhost:7159/api///', 'http://localhost:7159/api'],
    ['local', 'http://127.0.0.1:7159/api', 'http://127.0.0.1:7159/api'],
    ['local', 'http://[::1]:7159/api', 'http://[::1]:7159/api'],
    ['dev', 'https://dev.example.test/prefix/api/', 'https://dev.example.test/prefix/api'],
  ])('normalizes %s configuration at %s', (environment, apiBaseUrl, expected) => {
    const input = { ...CONFIG_FIXTURE, environment, apiBaseUrl };
    const config = validateConfig(input);
    expect(config).toEqual({ ...CONFIG_FIXTURE, environment, apiBaseUrl: expected });
  });

  it.each([
    null,
    { ...CONFIG_FIXTURE, environment: 'test' },
    { ...CONFIG_FIXTURE, apiBaseUrl: 123 },
    { ...CONFIG_FIXTURE, apiBaseUrl: '' },
    { ...CONFIG_FIXTURE, auth: {} },
  ])('rejects invalid configuration shape: %j', (input) => {
    expect(() => validateConfig(input)).toThrow('Invalid configuration shape');
  });

  it.each([
    '/api',
    'https:///example.test/api',
    ' https://example.test',
    'https://example.test\\api',
    'https://user:password@example.test',
    'https://example.test/?key=private',
    'https://',
    'http://example.test',
  ])('rejects an ambiguous or unsafe URL: %s', (apiBaseUrl) => {
    expect(() => validateConfig({ ...CONFIG_FIXTURE, environment: 'local', apiBaseUrl })).toThrow(
      'Invalid apiBaseUrl',
    );
  });

  it.each(['dev', 'prod'])('rejects loopback and HTTP in %s', (environment) => {
    for (const apiBaseUrl of [
      'http://example.test',
      'https://localhost',
      'https://127.0.0.1',
      'https://[::1]',
      'https://[::ffff:127.0.0.1]',
    ]) {
      expect(() => validateConfig({ ...CONFIG_FIXTURE, environment, apiBaseUrl })).toThrow(
        'Invalid apiBaseUrl',
      );
    }
  });

  it('freezes the validated configuration and nested authentication settings', () => {
    const config = validateConfig(CONFIG_FIXTURE);
    expect(Object.isFrozen(config)).toBe(true);
    expect(Object.isFrozen(config.auth)).toBe(true);
    expect(Object.isFrozen(config.auth.apiScopes)).toBe(true);
  });

  it.each([
    { clientId: 'invalid' },
    { clientSecret: 'must-not-be-in-a-browser' },
    { apiScopes: [] },
    { apiScopes: ['openid'] },
    { apiScopes: ['api://example-api/Images.Render\r\ninvalid'] },
    { authority: 'http://tenant.example.test/' },
    { authority: 'https://user:password@tenant.example.test/' },
    { authority: 'https:///tenant.example.test/' },
    { redirectUri: 'https://ui.example.test/other-page' },
    { redirectUri: 'https://other.example.test/redirect.html' },
    { redirectUri: 'https://ui.example.test/redirect.html?next=https://other.example.test' },
    { postLogoutRedirectUri: 'https://ui.example.test/redirect.html' },
    { postLogoutRedirectUri: 'https://other.example.test/' },
    { redirectUri: 'https://ui.example.test/#token' },
  ])('rejects unsafe authentication settings: %j', (auth) => {
    expect(() =>
      validateConfig({ ...CONFIG_FIXTURE, auth: { ...CONFIG_FIXTURE.auth, ...auth } }),
    ).toThrow();
  });
});
