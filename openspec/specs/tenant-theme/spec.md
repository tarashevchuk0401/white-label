# tenant-theme Specification

## Purpose

Lets each tenant brand the application with its own color palette, two
fonts, and a spacing value, fetched from the backend and applied on the
frontend before the app renders.

## Requirements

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

### Requirement: Authenticated Theme Update
The system SHALL allow an authenticated user with the Admin role to replace the current tenant's
theme configuration — name, color palette, logo URL, favicon URL, heading font, body font, and
spacing unit — in a single request, resolved against the tenant from the caller's own session.

#### Scenario: Admin updates theme
- **WHEN** an Admin submits a new theme configuration for their tenant
- **THEN** the tenant's stored name, colors, logo, favicon, fonts, and spacing unit are replaced with the submitted values
- **AND** the response returns the updated configuration in the same shape as the existing tenant-config fetch

### Requirement: Theme Update Restricted to Admin Role
The system SHALL reject a theme update from any caller who is not authenticated, or who is
authenticated but does not hold the Admin role.

#### Scenario: Unauthenticated request rejected
- **WHEN** a theme update is submitted with no valid access token
- **THEN** the request is rejected and no tenant data is changed

#### Scenario: Non-Admin request rejected
- **WHEN** a theme update is submitted by an authenticated user who does not hold the Admin role
- **THEN** the request is rejected and no tenant data is changed

### Requirement: No Content Validation on Theme Update
The system SHALL persist the submitted theme field values as-is, without validating color format,
font family names, or the spacing unit's range — consistent with how these fields are already
treated when set through tenant provisioning.

#### Scenario: Unusual values accepted
- **WHEN** an Admin submits a theme update with a non-standard color value, an arbitrary font name, or an unusual spacing number
- **THEN** the values are stored and returned exactly as submitted, with no rejection or alteration

### Requirement: Theme Settings Access Restricted to Admin
The system SHALL make the theme-editing interface reachable only to a signed-in user whose role is
Admin; a signed-in user without that role SHALL NOT be able to reach it.

#### Scenario: Admin reaches theme settings
- **WHEN** a signed-in Admin navigates to the theme-settings page
- **THEN** the page loads, pre-filled with the current tenant's theme configuration for editing

#### Scenario: Non-Admin cannot reach theme settings
- **WHEN** a signed-in user who is not an Admin attempts to navigate to the theme-settings page
- **THEN** they are not shown the page

### Requirement: Theme Re-Applied Immediately After Update
The system SHALL apply a successfully saved theme update to the current page immediately, without
requiring a page reload.

#### Scenario: Live reapply after save
- **WHEN** an Admin saves a theme update and the request succeeds
- **THEN** the page's colors, fonts, spacing, and title reflect the updated theme without a reload

### Requirement: Invalid Input Blocked Before Submission
The system SHALL prevent a theme update request from being sent when the admin's edited input is
not valid JSON, and SHALL show an error instead.

#### Scenario: Malformed JSON not submitted
- **WHEN** an Admin edits the theme configuration into a value that is not valid JSON and attempts to save
- **THEN** no request is sent to update the tenant
- **AND** an error is shown indicating the input is not valid JSON
