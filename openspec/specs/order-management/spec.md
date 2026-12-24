# order-management Specification

## Purpose

Turns a signed-in user's cart into a placed order with a durable record of what was ordered and
at what price, and lets that user read back their own order history.

## Requirements

### Requirement: Placing an order creates it from the current cart
Activating checkout SHALL create one order from the signed-in user's current cart, with one order
item per cart item carrying that item's quantity and a snapshot of the dish's name and price at
the moment of placement, then empty the cart.

#### Scenario: Successful checkout
- **WHEN** a signed-in user with items in their cart places an order
- **THEN** an order is created containing one item per cart item, each with that item's quantity
  and the dish's current name and price, and the cart is then empty

#### Scenario: Snapshot is independent of later menu changes
- **WHEN** a dish's price is changed, or the dish is deleted, after an order containing it was
  placed
- **THEN** that order's item still shows the name and price captured at the time it was placed

### Requirement: Checkout rejects an empty cart
Placing an order SHALL be rejected when the signed-in user's cart has no items, and SHALL create
no order.

#### Scenario: Checkout with an empty cart
- **WHEN** a signed-in user with no items in their cart attempts to place an order
- **THEN** the request is rejected and no order is created

### Requirement: Checkout rejects a cart containing an unavailable or deleted dish
Placing an order SHALL be rejected, leaving the cart unchanged, when any item in the cart
references a dish that is now unavailable or no longer exists; the rejection SHALL identify which
item(s) are the problem.

#### Scenario: Cart contains a now-unavailable dish
- **WHEN** a signed-in user attempts to place an order while their cart contains a dish that has
  since become unavailable
- **THEN** the request is rejected, naming that item, no order is created, and the cart is
  unchanged

### Requirement: A new order starts in Submitted status
Every order SHALL be created with its status set to Submitted. This change introduces no action
that changes an order's status after creation.

#### Scenario: Status on creation
- **WHEN** an order is successfully placed
- **THEN** its status is Submitted

### Requirement: An order has one of a fixed set of statuses
An order's status SHALL be one of: Submitted, InProgress, Completed, or Cancelled.

#### Scenario: Status is always one of the defined values
- **WHEN** an order's status is read, however it was set
- **THEN** it is one of Submitted, InProgress, Completed, or Cancelled

### Requirement: A signed-in user can read their own order history
A signed-in user SHALL be able to read a list of every order they have placed, each including its
items (dish name, unit price, and quantity as recorded at placement), its status, its total, and
when it was placed, ordered most-recently-placed first.

#### Scenario: User with past orders
- **WHEN** a signed-in user who has placed orders requests their order history
- **THEN** the response lists every order they placed, newest first, each with its items, status,
  total, and placement time

#### Scenario: User with no past orders
- **WHEN** a signed-in user who has never placed an order requests their order history
- **THEN** the response is an empty list, not an error

### Requirement: Order history is reachable only by its owner, within its own tenant
A user SHALL only ever be able to read their own orders, never another user's, in the same tenant
or another.

#### Scenario: Caller receives only their own orders
- **WHEN** two users in the same tenant have each placed orders and each requests their order
  history
- **THEN** each receives only the orders they themselves placed

### Requirement: The History of orders tab presents the user's order history
The History of orders tab SHALL list the signed-in user's orders, each showing its placement time,
status, items (with quantity and snapshotted price), and total, newest first.

#### Scenario: Viewing orders in the tab
- **WHEN** a signed-in user with past orders selects the History of orders tab
- **THEN** their orders are listed newest first, each showing its placement time, status, items,
  and total

#### Scenario: Viewing the tab with no past orders
- **WHEN** a signed-in user with no past orders selects the History of orders tab
- **THEN** the tab indicates there is no order history yet, rather than an empty or broken list
