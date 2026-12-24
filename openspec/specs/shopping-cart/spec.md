# shopping-cart Specification

## Purpose

Gives a signed-in user a persistent cart — the dishes they intend to order and how many of
each — that survives across sessions until they check out or remove the items themselves.

## Requirements

### Requirement: A signed-in user has one persistent cart
A signed-in user SHALL have exactly one cart, created automatically the first time they add a
dish, and persisting across sessions until its items are removed or it is checked out.

#### Scenario: First add creates the cart
- **WHEN** a signed-in user with no existing cart adds a dish
- **THEN** a cart is created for them containing that dish at quantity 1

#### Scenario: Cart persists across sessions
- **WHEN** a signed-in user adds items to their cart, signs out, and signs back in
- **THEN** their cart still contains those items

#### Scenario: A user's cart is isolated from other users'
- **WHEN** two different signed-in users each add dishes to their own carts
- **THEN** each user's cart contains only the items they added

### Requirement: Adding a dish to the cart increments its quantity
Adding a dish already in the cart SHALL increase that item's quantity by one rather than creating
a duplicate line; adding a dish not yet in the cart SHALL add it at quantity 1.

#### Scenario: Adding a new dish
- **WHEN** a user adds a dish that is not currently in their cart
- **THEN** the cart gains a new item for that dish at quantity 1

#### Scenario: Adding an already-present dish
- **WHEN** a user adds a dish that is already in their cart at quantity 2
- **THEN** that item's quantity becomes 3, and no second line for the same dish is created

### Requirement: Only an available dish from the resolved tenant can be added
Adding a dish SHALL be rejected if the dish does not exist in the current tenant's menu, or if it
exists but is marked unavailable.

#### Scenario: Dish does not exist
- **WHEN** a user attempts to add a dish id that does not exist in their tenant's menu
- **THEN** the add is rejected and the cart is unchanged

#### Scenario: Dish is unavailable
- **WHEN** a user attempts to add a dish that exists but is marked unavailable
- **THEN** the add is rejected and the cart is unchanged

### Requirement: A user can change a cart item's quantity
A signed-in user SHALL be able to set a cart item's quantity to any whole number of 1 or greater.
Setting a quantity to 0 or lower SHALL be rejected rather than silently removing the item.

#### Scenario: Increasing quantity
- **WHEN** a user sets a cart item's quantity from 1 to 4
- **THEN** the item's quantity becomes 4

#### Scenario: Rejecting a non-positive quantity
- **WHEN** a user attempts to set a cart item's quantity to 0
- **THEN** the request is rejected and the item's quantity is unchanged

### Requirement: A user can remove an item from their cart
A signed-in user SHALL be able to remove a single item from their cart, leaving the rest of the
cart unchanged.

#### Scenario: Removing one of several items
- **WHEN** a user removes one item from a cart containing several
- **THEN** that item is gone and the other items remain with their quantities unchanged

### Requirement: A cart operation acts only on the caller's own cart
Adding, changing the quantity of, or removing a cart item SHALL act only on the cart belonging to
the authenticated caller, never on another user's cart.

#### Scenario: Caller cannot modify another user's cart
- **WHEN** a signed-in user attempts to change the quantity of or remove an item by an id that
  belongs to a different user's cart
- **THEN** the request is rejected and the other user's cart is unchanged

### Requirement: The cart page shows live item details and a total
The cart page SHALL show, for each item, the dish's current name and unit price (not a stored
snapshot), its quantity, and a running total of price × quantity across every item.

#### Scenario: Viewing a cart with items
- **WHEN** a signed-in user with items in their cart opens the cart page
- **THEN** each item shows its dish name, current unit price, and quantity, and the page shows the
  total across all items

#### Scenario: Viewing an empty cart
- **WHEN** a signed-in user with no items in their cart opens the cart page
- **THEN** the page indicates the cart is empty rather than showing a blank or broken list

### Requirement: The cart page lets the user adjust quantity and remove items inline
The cart page SHALL let the user change an item's quantity or remove it without leaving the page.

#### Scenario: Adjusting quantity from the cart page
- **WHEN** a user changes an item's quantity on the cart page
- **THEN** the cart reflects the new quantity and the page's total updates accordingly

#### Scenario: Removing an item from the cart page
- **WHEN** a user removes an item from the cart page
- **THEN** that item disappears from the page and the total updates accordingly
