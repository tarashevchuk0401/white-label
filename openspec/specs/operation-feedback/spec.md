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

### Requirement: A successful profile save shows a confirmation toast
Saving the user's profile details successfully SHALL show a success toast.

#### Scenario: Profile saved
- **WHEN** a signed-in user saves their profile details and the request succeeds
- **THEN** a success toast is shown

### Requirement: A failed profile save shows an error popup
A profile save that the server rejects or that fails to reach the server SHALL show an error popup
stating the failure, rather than failing with no visible feedback, and SHALL leave the user's
entered values in the form so they are not lost.

#### Scenario: Profile save request fails
- **WHEN** a signed-in user saves their profile details and the request fails
- **THEN** an error popup is shown stating the save failed, and the form still shows the values
  the user entered

### Requirement: A failed profile load shows an error without blanking the page
Failing to load the user's profile SHALL show a visible error on the User Info tab rather than
silently rendering empty fields.

#### Scenario: Profile load fails
- **WHEN** a signed-in user opens the User Info tab and the profile request fails
- **THEN** a visible error is shown on the tab instead of an empty form presented as the user's
  current details

### Requirement: A successful cart operation shows a confirmation toast
Adding a dish to the cart, changing a cart item's quantity, or removing a cart item successfully
SHALL show a success toast.

#### Scenario: Dish added
- **WHEN** a user adds a dish to their cart and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Quantity changed
- **WHEN** a user changes a cart item's quantity and the request succeeds
- **THEN** a success toast is shown

#### Scenario: Item removed
- **WHEN** a user removes a cart item and the request succeeds
- **THEN** a success toast is shown

### Requirement: A failed cart operation shows an error popup
A cart add, quantity-change, or remove request that the server rejects or that fails to reach the
server SHALL show an error popup stating the failure, rather than failing with no visible
feedback.

#### Scenario: Cart request fails
- **WHEN** a user's add, quantity-change, or remove request for a cart item fails
- **THEN** an error popup is shown stating the operation failed, and the cart page is left showing
  its last-known contents

### Requirement: A successfully placed order shows a confirmation toast
Placing an order successfully SHALL show a success toast.

#### Scenario: Order placed
- **WHEN** a user places an order and the request succeeds
- **THEN** a success toast is shown

### Requirement: A rejected checkout shows an error popup naming the problem
A checkout request that the server rejects SHALL show an error popup stating the failure — naming
the offending item(s) when the server identified one — rather than failing with no visible
feedback, and SHALL leave the cart showing its last-known contents.

#### Scenario: Checkout fails
- **WHEN** a user's checkout request fails
- **THEN** an error popup is shown stating the failure, and the cart page still shows the items
  that were in the cart
