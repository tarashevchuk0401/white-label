export interface TenantConfig {
  slug: string;
  name: string;
  primaryColor: string;
  secondaryColor: string;
  logoUrl: string | null;
  faviconUrl: string | null;
  headingFont: string;
  bodyFont: string;
  spacingUnitPx: number;
  enabledModules: string[];
}

/**
 * The editable subset of TenantConfig sent to PUT /api/tenant-config — everything except `slug`
 * (routing-sensitive) and `enabledModules` (module management, not branding). Matches the
 * backend's UpdateTenantConfigRequest shape.
 */
export interface TenantConfigUpdate {
  name: string;
  primaryColor: string;
  secondaryColor: string;
  logoUrl: string | null;
  faviconUrl: string | null;
  headingFont: string | null;
  bodyFont: string | null;
  spacingUnitPx: number | null;
}
