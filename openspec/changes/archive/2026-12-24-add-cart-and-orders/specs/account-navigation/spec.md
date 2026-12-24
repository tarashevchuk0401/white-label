# Spec Delta

## ADDED Requirements

### Requirement: The cart page shows the user's real cart
The cart page SHALL show the signed-in user's actual cart contents and let them act on it, rather
than placeholder content.

#### Scenario: Viewing the cart page
- **WHEN** a signed-in user opens the cart page
- **THEN** the page shows their actual cart items (or that the cart is empty), not placeholder
  content

## REMOVED Requirements

### Requirement: The cart page shows placeholder content
**Reason**: The cart page now shows the user's real, persisted cart (see the `shopping-cart`
capability) instead of a placeholder.
**Migration**: None — this was always a temporary placeholder with no data or behavior for
anything downstream to depend on.
