# Spec Delta

## ADDED Requirements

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
