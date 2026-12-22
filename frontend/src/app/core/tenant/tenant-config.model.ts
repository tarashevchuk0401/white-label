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
