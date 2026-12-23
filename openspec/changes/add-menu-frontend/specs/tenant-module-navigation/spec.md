# Spec Delta

## Purpose

Lets the frontend show navigation and conditionally render UI based on which modules the current
tenant has enabled, reusing the tenant's existing config as the single source of truth.

## ADDED Requirements

### Requirement: App shows a persistent, tenant-branded toolbar
The application SHALL render a toolbar on every route, displaying the current tenant's logo when
one is set, or the tenant's name as a text fallback when it is not.

#### Scenario: Tenant has a logo
- **WHEN** the current tenant's config has a non-null `logoUrl`
- **THEN** the toolbar renders that logo image

#### Scenario: Tenant has no logo
- **WHEN** the current tenant's config has a null `logoUrl`
- **THEN** the toolbar renders the tenant's name as text instead

### Requirement: Toolbar shows a navigation button only for each enabled module
The toolbar SHALL show one navigation button for each of Menu, About us, Contact, and Info only
when that module is enabled for the current tenant, in that fixed order, and SHALL show no button
for a module that is not enabled.

#### Scenario: Some modules enabled
- **WHEN** the current tenant has `Menu` and `Contact` enabled but not `About us` or `Info`
- **THEN** the toolbar shows buttons for Menu and Contact only, in that order

#### Scenario: No modules enabled
- **WHEN** the current tenant has none of Menu, About us, Contact, or Info enabled
- **THEN** the toolbar shows no navigation buttons

#### Scenario: Activating an enabled module's button navigates to its page
- **WHEN** a user activates the toolbar button for an enabled module
- **THEN** the application navigates to that module's page

### Requirement: A reusable directive conditionally renders content based on module-enabled state
The application SHALL provide a structural directive that renders its host content only when a
named module is enabled for the current tenant, and renders nothing otherwise.

#### Scenario: Directive renders content for an enabled module
- **WHEN** content is marked with the directive for a module that is enabled for the current tenant
- **THEN** that content is rendered

#### Scenario: Directive omits content for a disabled module
- **WHEN** content is marked with the directive for a module that is not enabled for the current tenant
- **THEN** that content is not rendered

### Requirement: A disabled module's route is unreachable
Navigating directly to a module's route SHALL NOT render that module's page when the module is not
enabled for the current tenant.

#### Scenario: Direct navigation to a disabled module's route
- **WHEN** a user navigates directly to a module's route while that module is not enabled for the current tenant
- **THEN** that module's page does not render

### Requirement: Toolbar shows authentication actions based on sign-in state
The toolbar SHALL show a Login action and a Register action when no user is signed in, and SHALL
show a Logout action instead when a user is signed in.

#### Scenario: Signed out
- **WHEN** no user is signed in
- **THEN** the toolbar shows Login and Register actions and no Logout action

#### Scenario: Signed in
- **WHEN** a user is signed in
- **THEN** the toolbar shows a Logout action and no Login or Register action

#### Scenario: Activating Logout signs the user out
- **WHEN** a signed-in user activates the toolbar's Logout action
- **THEN** the user is signed out and navigated to the login page

### Requirement: Toolbar shows an admin-only Theme Settings link when signed in as admin
The toolbar SHALL show a link to the theme settings page only when a user with the admin role is
signed in.

#### Scenario: Signed in as admin
- **WHEN** a user with the admin role is signed in
- **THEN** the toolbar shows a Theme Settings link

#### Scenario: Signed in as a non-admin user
- **WHEN** a signed-in user does not have the admin role
- **THEN** the toolbar shows no Theme Settings link

### Requirement: Toolbar adapts its presentation to viewport size
The toolbar SHALL present its branding, module buttons, and authentication actions as a top bar on
a desktop-sized viewport, and as a left-side drawer opened from a toggle control on a mobile-sized
viewport, with the same content available either way.

#### Scenario: Desktop viewport
- **WHEN** the viewport is desktop-sized
- **THEN** the toolbar renders as a top bar containing its branding, module buttons, and authentication actions

#### Scenario: Mobile viewport
- **WHEN** the viewport is mobile-sized
- **THEN** the toolbar's branding, module buttons, and authentication actions are available in a left-side drawer opened from a toggle control

### Requirement: Menu is the application's default and fallback destination
Navigating to the application's root path, or to any path that matches no defined route, SHALL
navigate to the menu page.

#### Scenario: Visiting the root path
- **WHEN** a visitor navigates to the application's root path
- **THEN** the menu page renders

#### Scenario: Visiting an unmatched path
- **WHEN** a visitor navigates to a path that matches no defined route
- **THEN** the menu page renders
