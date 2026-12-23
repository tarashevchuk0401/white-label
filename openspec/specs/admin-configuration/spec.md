# Admin Configuration Specification

## Purpose

Gives admins one consolidated, tabbed place to reach every admin-facing configuration surface —
starting with theme editing, menu management, and placeholders for future content areas — gated
the same way the rest of the app gates admin access and tenant-enabled modules.

## Requirements

### Requirement: Configuration page is reachable only by a signed-in Admin
The configuration page SHALL be reachable only by an authenticated user with the Admin role; any
other caller SHALL NOT be able to reach it.

#### Scenario: Admin reaches the configuration page
- **WHEN** a signed-in Admin navigates to the configuration page
- **THEN** the page loads

#### Scenario: Non-Admin cannot reach the configuration page
- **WHEN** a signed-in user who is not an Admin attempts to navigate to the configuration page
- **THEN** they are not shown the page

#### Scenario: Unauthenticated caller cannot reach the configuration page
- **WHEN** an unauthenticated caller attempts to navigate to the configuration page
- **THEN** they are not shown the page

### Requirement: Toolbar provides a single link to the configuration page for admins
The toolbar SHALL show a link to the configuration page only when a user with the Admin role is
signed in, replacing the previous separate theme-settings link.

#### Scenario: Signed in as admin
- **WHEN** a user with the Admin role is signed in
- **THEN** the toolbar shows a link to the configuration page

#### Scenario: Signed in as a non-admin user
- **WHEN** a signed-in user does not have the Admin role
- **THEN** the toolbar shows no link to the configuration page

### Requirement: Configuration page organizes its content into tabs
The configuration page SHALL present its content as tabs: Theme, Menu, About us, and Info.

#### Scenario: Tabs are present
- **WHEN** an Admin on a tenant with every module enabled views the configuration page
- **THEN** Theme, Menu, About us, and Info tabs are all present

### Requirement: Menu, About us, and Info tabs are shown only when their module is enabled
The Menu, About us, and Info tabs SHALL each be shown only when the corresponding module is
enabled for the current tenant; the Theme tab SHALL always be shown.

#### Scenario: Some modules enabled
- **WHEN** the current tenant has Menu enabled but not About us or Info
- **THEN** the configuration page shows the Theme and Menu tabs only

#### Scenario: No optional modules enabled
- **WHEN** the current tenant has none of Menu, About us, or Info enabled
- **THEN** the configuration page shows only the Theme tab

### Requirement: Theme tab provides the existing theme-editing capability
The Theme tab SHALL provide the same theme-editing capability previously reachable at a dedicated
theme-settings page, with no change to that editing behavior.

#### Scenario: Editing theme from the Theme tab
- **WHEN** an Admin selects the Theme tab and submits an updated theme configuration
- **THEN** the tenant's theme configuration is updated the same way it was through the previous theme-settings page

### Requirement: About us and Info tabs show placeholder content
The About us and Info tabs SHALL each show placeholder content indicating that content management
for that area is not yet available, rather than an empty or broken tab.

#### Scenario: Viewing a placeholder tab
- **WHEN** an Admin selects the About us or Info tab
- **THEN** the tab shows placeholder content instead of an editable form
