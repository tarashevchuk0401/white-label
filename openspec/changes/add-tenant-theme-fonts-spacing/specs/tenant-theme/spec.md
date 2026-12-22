# Spec Delta

## Purpose

Lets each tenant brand the application with its own color palette, two
fonts, and a spacing value, fetched from the backend and applied on the
frontend before the app renders.

## ADDED Requirements

### Requirement: Tenant Theme Configuration Delivery
The system SHALL expose each tenant's theme configuration — color palette,
heading font, body font, and spacing unit — through the existing anonymous
tenant-config endpoint, resolved via the same pre-auth tenant resolution
used for the rest of that endpoint's response.

#### Scenario: Fetching theme config for a resolved tenant
- **WHEN** a client requests the tenant-config endpoint for a tenant that has been resolved (subdomain or dev header/query param)
- **THEN** the response includes `primaryColor`, `secondaryColor`, `headingFont`, `bodyFont`, and `spacingUnitPx`

### Requirement: Default Theme Values
The system SHALL supply default values for heading font, body font, and
spacing unit when a tenant has not configured them, so a tenant created
without theme extras still renders consistently rather than with missing or
empty values.

#### Scenario: Tenant without configured fonts or spacing
- **WHEN** a tenant has no theme extras configured
- **THEN** the tenant-config response reports "Roboto" for both `headingFont` and `bodyFont`, and `8` for `spacingUnitPx`

### Requirement: Frontend Applies Theme Before Rendering
The system SHALL apply a tenant's full theme — color palette, fonts, and
spacing — as CSS custom properties on the document root before the
application renders any route, so no unthemed content is visible.

#### Scenario: Bootstrap applies full theme
- **WHEN** the frontend's app initializer fetches the tenant config
- **THEN** `--color-primary`, `--color-secondary`, `--mat-sys-primary`, `--mat-sys-tertiary`, `--font-heading`, `--font-body`, and `--space-unit` are all set on the document root before the application renders, and the document title is set to the tenant's name

### Requirement: Dynamic Font Loading
The system SHALL load a tenant's configured heading and body fonts from
Google Fonts at runtime, so tenant-chosen fonts actually render without a
separate build per tenant, replacing whatever font stylesheet was
previously loaded.

#### Scenario: Tenant-specific fonts are loaded
- **WHEN** the frontend applies a tenant theme with `headingFont` "Playfair Display" and `bodyFont` "Lato"
- **THEN** a Google Fonts stylesheet requesting both "Playfair Display" and "Lato" is present in the document head
- **AND** any font stylesheet loaded for a previous tenant's theme is no longer present

### Requirement: Spacing Represented as a Single Base Unit
The system SHALL represent a tenant's spacing preference as a single base
unit in pixels, rather than a full named spacing scale, exposed as one CSS
custom property that other styles can reference or multiply.

#### Scenario: Spacing unit applied
- **WHEN** the frontend applies a tenant theme with `spacingUnitPx` of 10
- **THEN** the `--space-unit` custom property on the document root is set to "10px"

### Requirement: Branding Metadata Applied
The system SHALL apply a tenant's logo and favicon, when configured, in
addition to color, font, and spacing theming.

#### Scenario: Favicon configured
- **WHEN** a tenant's theme config includes a `faviconUrl`
- **THEN** the document's favicon `<link>` href is updated to that URL

#### Scenario: Favicon not configured
- **WHEN** a tenant's theme config has no `faviconUrl`
- **THEN** the document's favicon is left unchanged
