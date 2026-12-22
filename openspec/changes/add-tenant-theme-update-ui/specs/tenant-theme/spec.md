# Spec Delta

## Purpose

Lets each tenant brand the application with its own color palette, logo, favicon, fonts, and
spacing, both delivered to the frontend and — as of this change — updated by an authorized user.

## ADDED Requirements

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
