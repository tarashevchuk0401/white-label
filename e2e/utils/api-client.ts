import { APIRequestContext } from '@playwright/test';

export const API_BASE_URL = process.env.E2E_API_URL ?? 'http://localhost:5080';

export interface Tenant {
  id: string;
  slug: string;
}

/** Seeds a tenant directly through the dev-only /api/dev/tenants endpoint (never via the UI). */
export async function createTenant(
  request: APIRequestContext,
  overrides: { name?: string; enabledModules?: string[] } = {},
): Promise<Tenant> {
  const slug = `e2e-${Date.now()}-${Math.random().toString(36).slice(2, 8)}`;

  const response = await request.post(`${API_BASE_URL}/api/dev/tenants`, {
    data: {
      slug,
      name: overrides.name ?? `E2E Tenant ${slug}`,
      enabledModules: overrides.enabledModules ?? [],
    },
  });

  if (!response.ok()) {
    throw new Error(`Failed to create tenant: ${response.status()} ${await response.text()}`);
  }

  return response.json();
}

export async function registerUser(
  request: APIRequestContext,
  tenantSlug: string,
  email: string,
  password: string,
): Promise<void> {
  const response = await request.post(`${API_BASE_URL}/api/auth/register`, {
    headers: { 'X-Tenant-Id': tenantSlug },
    data: { email, password },
  });

  if (!response.ok()) {
    throw new Error(`Failed to register user: ${response.status()} ${await response.text()}`);
  }
}

/**
 * Logs in through the BrowserContext's own request API (not the global `request` fixture) so the
 * httpOnly refresh-token cookie it receives lands in the same cookie jar the browser pages use —
 * the app's silent-refresh-on-bootstrap (see auth-session-init.ts) then picks the session up on
 * first navigation, without ever driving the login form.
 */
export async function loginViaApi(
  contextRequest: APIRequestContext,
  tenantSlug: string,
  email: string,
  password: string,
): Promise<void> {
  const response = await contextRequest.post(`${API_BASE_URL}/api/auth/login`, {
    headers: { 'X-Tenant-Id': tenantSlug },
    data: { email, password },
  });

  if (!response.ok()) {
    throw new Error(`Failed to log in: ${response.status()} ${await response.text()}`);
  }
}
