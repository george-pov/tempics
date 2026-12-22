import { Validator } from '@cfworker/json-schema';
import type { Schema } from '@cfworker/json-schema';
import schema from './config.schema.json' with { type: 'json' };
import type { RuntimeConfig } from './runtime-config';

const validator = new Validator(schema as Schema, '7');
const REDIRECT_PATH = '/redirect.html';
const LOCAL_HTTP_HOSTS = ['localhost', '127.0.0.1', '[::1]'];

export function validateConfig(value: unknown): RuntimeConfig {
  if (!validator.validate(value).valid) {
    throw new Error('Invalid configuration shape');
  }

  const config = value as RuntimeConfig;
  const isLocal = config.environment === 'local';
  const auth = validateAuthConfig(config.auth, isLocal);
  const apiBaseUrl = validateApiBaseUrl(config.apiBaseUrl, isLocal);
  return Object.freeze({ environment: config.environment, apiBaseUrl, auth });
}

function validateAuthConfig(auth: RuntimeConfig['auth'], isLocal: boolean): RuntimeConfig['auth'] {
  const authority = validateAuthUrl(auth.authority, false);
  const redirect = validateAuthUrl(auth.redirectUri, isLocal);
  const logout = validateAuthUrl(auth.postLogoutRedirectUri, isLocal);

  // Existing runtime files specify the application root for both URLs.
  if (redirect.pathname === '/') redirect.pathname = REDIRECT_PATH;
  if (
    redirect.origin !== logout.origin ||
    redirect.pathname !== REDIRECT_PATH ||
    logout.pathname !== '/'
  ) {
    throw new Error('Invalid authentication redirect URLs');
  }

  return Object.freeze({
    ...auth,
    authority: authority.href.replace(/\/+$/, ''),
    redirectUri: redirect.href,
    postLogoutRedirectUri: logout.href,
    apiScopes: Object.freeze([...auth.apiScopes]),
  });
}

function validateAuthUrl(value: string, allowLocalHttp: boolean): URL {
  if (!/^https?:\/\/[^/]/i.test(value) || /[\s\\?#@]/u.test(value)) {
    throw new Error('Invalid authentication URL');
  }
  const url = new URL(value);
  const localHttp = allowLocalHttp && LOCAL_HTTP_HOSTS.includes(url.hostname);
  if (url.protocol !== 'https:' && !(url.protocol === 'http:' && localHttp)) {
    throw new Error('Invalid authentication URL');
  }
  return url;
}

function validateApiBaseUrl(apiBaseUrl: string, isLocal: boolean): string {
  // Reject ambiguous spellings before URL canonicalization.
  if (!/^https?:\/\//i.test(apiBaseUrl) || /[\s\\?#]/u.test(apiBaseUrl)) {
    throw new Error('Invalid apiBaseUrl');
  }

  let url: URL;
  try {
    url = new URL(apiBaseUrl);
  } catch {
    throw new Error('Invalid apiBaseUrl');
  }

  const host = url.hostname.toLowerCase().replace(/\.$/, '');
  const loopback =
    host === 'localhost' ||
    host === '[::1]' ||
    /^127(?:\.\d{1,3}){3}$/.test(host) ||
    /^\[::ffff:7f[0-9a-f]{2}:/.test(host);
  const localHttp = isLocal && LOCAL_HTTP_HOSTS.includes(host);
  const apiAuthority = apiBaseUrl.slice(apiBaseUrl.indexOf('//') + 2).split('/')[0];
  if (
    !apiAuthority ||
    !url.hostname ||
    apiAuthority.includes('@') ||
    url.username ||
    url.password ||
    (url.protocol !== 'https:' && !(url.protocol === 'http:' && localHttp)) ||
    (!isLocal && loopback)
  ) {
    throw new Error('Invalid apiBaseUrl');
  }

  return url.href.replace(/\/+$/, '');
}
