# operation-feedback Specification

## Purpose

Gives the user a visible success or failure signal for login, logout, and menu category/dish
create/update/delete operations, instead of those operations succeeding or failing silently.

## Requirements

### Requirement: A successful login shows a confirmation toast
Logging in successfully SHALL show a success toast before navigating away from the login page.

#### Scenario: Successful login
- **WHEN** a user submits valid credentials and the login request succeeds
- **THEN** a success toast is shown

### Requirement: A failed login shows an error popup
A login attempt rejected by the server SHALL show an error popup stating the failure, rather than
failing with no visible feedback.

#### Scenario: Invalid credentials
- **WHEN** a user submits credentials the server rejects
- **THEN** an error popup is shown stating the login failed

### Requirement: Logout always reaches the login page, with a toast or popup depending on outcome
Logging out SHALL navigate to the login page regardless of whether the server-side logout request
succeeds, showing a success toast when it succeeds and an error popup when it fails.

#### Scenario: Logout succeeds
- **WHEN** a signed-in user logs out and the server-side logout request succeeds
- **THEN** a success toast is shown and the user is navigated to the login page

#### Scenario: Logout's server request fails
- **WHEN** a signed-in user logs out and the server-side logout request fails
- **THEN** an error popup is shown and the user is still navigated to the login page

### Requirement: A successful category operation shows a confirmation toast
Creating, updating, or deleting a menu category successfully SHALL show a success toast.

#### Scenario: Category created
- **WHEN** an admin creates a menu category and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Category renamed
- **WHEN** an admin renames a menu category and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Category deleted
- **WHEN** an admin deletes a menu category and the request succeeds
- **THEN** a success toast is shown

### Requirement: A successful dish operation shows a confirmation toast
Creating, updating, or deleting a dish successfully SHALL show a success toast.

#### Scenario: Dish created
- **WHEN** an admin creates a dish and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Dish updated
- **WHEN** an admin updates a dish and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Dish deleted
- **WHEN** an admin deletes a dish and the request succeeds
- **THEN** a success toast is shown

### Requirement: A failed category or dish operation shows an error popup
A create, update, or delete request for a menu category or dish that the server rejects or that
fails to reach the server SHALL show an error popup stating the failure, rather than failing with
no visible feedback.

#### Scenario: Create, update, or delete request fails
- **WHEN** an admin's create, update, or delete request for a menu category or dish fails
- **THEN** an error popup is shown stating the operation failed, and the affected table is left showing its last-known data
