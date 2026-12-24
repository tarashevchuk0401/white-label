# account-navigation Specification

## Purpose

Defines how a user reaches authentication actions and account-scoped destinations from the app
shell — one consolidated account menu instead of a row of toolbar buttons that grows with every
new account area — and which of those destinations require a signed-in user.

## Requirements

### Requirement: The toolbar exposes account actions through a single account menu
The toolbar SHALL present its authentication actions and account-scoped destinations inside one
menu, opened from a single account control, rather than as individually visible toolbar buttons.

#### Scenario: Account control is present
- **WHEN** a user views any page of the application
- **THEN** the toolbar shows one account control, and no Login, Register, Profile, Cart, or Logout
  action is visible until that control is activated

#### Scenario: Opening the menu
- **WHEN** a user activates the toolbar's account control
- **THEN** the account menu opens and its entries become visible

### Requirement: The account menu's entries depend on sign-in state
The account menu SHALL offer Login and Register when no user is signed in, and Profile, Cart, and
Logout when a user is signed in.

#### Scenario: Signed out
- **WHEN** no user is signed in and the account menu is opened
- **THEN** it shows Login and Register, and shows no Profile, Cart, or Logout entry

#### Scenario: Signed in
- **WHEN** a user is signed in and the account menu is opened
- **THEN** it shows Profile, Cart, and Logout, and shows no Login or Register entry

### Requirement: Account menu entries navigate to their destinations
Activating an account menu entry SHALL take the user to that entry's destination, and activating
Logout SHALL sign the user out and take them to the login page.

#### Scenario: Navigating to the profile
- **WHEN** a signed-in user activates the Profile entry
- **THEN** the profile page renders

#### Scenario: Navigating to the cart
- **WHEN** a signed-in user activates the Cart entry
- **THEN** the cart page renders

#### Scenario: Signing in from the menu
- **WHEN** a signed-out user activates the Login entry
- **THEN** the login page renders

#### Scenario: Signing out from the menu
- **WHEN** a signed-in user activates the Logout entry
- **THEN** the user is signed out and the login page renders

### Requirement: The account menu is available at every viewport size
The account menu SHALL be reachable with the same entries whether the toolbar is presenting itself
as a desktop top bar or as a mobile drawer.

#### Scenario: Desktop viewport
- **WHEN** the viewport is desktop-sized
- **THEN** the account control is present in the top bar and opens the same menu entries

#### Scenario: Mobile viewport
- **WHEN** the viewport is mobile-sized
- **THEN** the account control is reachable from the toolbar's drawer and opens the same menu
  entries

### Requirement: The admin Configuration link stays outside the account menu
The admin-only link to the configuration page SHALL remain a directly visible toolbar action for a
signed-in admin, not an entry inside the account menu.

#### Scenario: Signed in as admin
- **WHEN** a user with the admin role is signed in
- **THEN** the configuration link is visible in the toolbar without opening the account menu

### Requirement: Profile and Cart require a signed-in user
The profile page and the cart page SHALL be reachable only by a signed-in user; an unauthenticated
visitor navigating directly to either SHALL be sent to the login page.

#### Scenario: Signed-in user navigates directly
- **WHEN** a signed-in user navigates directly to the profile or cart path
- **THEN** that page renders

#### Scenario: Unauthenticated visitor navigates directly
- **WHEN** an unauthenticated visitor navigates directly to the profile or cart path
- **THEN** the page does not render and the login page is shown instead

### Requirement: Profile and Cart are available to every tenant
The profile and cart destinations SHALL be available regardless of which optional modules a tenant
has enabled, the same way authentication itself is.

#### Scenario: Tenant with no optional modules enabled
- **WHEN** a signed-in user's tenant has no optional modules enabled
- **THEN** the account menu still offers Profile and Cart, and both pages render

### Requirement: The cart page shows the user's real cart
The cart page SHALL show the signed-in user's actual cart contents and let them act on it, rather
than placeholder content.

#### Scenario: Viewing the cart page
- **WHEN** a signed-in user opens the cart page
- **THEN** the page shows their actual cart items (or that the cart is empty), not placeholder
  content
