# Spec Delta

## Purpose

Lets a visitor browse a tenant's published menu — categories and dishes — without needing to
authenticate, rendered with the tenant's own branding.

## ADDED Requirements

### Requirement: Menu page is publicly accessible
The menu page SHALL render for any visitor, authenticated or not, when the current tenant has the
Menu module enabled.

#### Scenario: Unauthenticated visitor views the menu
- **WHEN** an unauthenticated visitor navigates to the menu page for a tenant with Menu enabled
- **THEN** the page renders that tenant's categories and dishes

### Requirement: Menu page lists the tenant's categories on the left
The menu page SHALL display the current tenant's menu categories in a list on the left side of the
screen.

#### Scenario: Categories are listed
- **WHEN** the menu page loads for a tenant with one or more menu categories
- **THEN** every one of that tenant's categories appears in the left-side list

### Requirement: Selecting a category filters the displayed dishes
Selecting a category in the left-side list SHALL show only the dishes belonging to that category;
selecting no category (or an "all" option) SHALL show every dish for the tenant.

#### Scenario: Selecting a specific category
- **WHEN** a visitor selects a category from the left-side list
- **THEN** only dishes belonging to that category are displayed

#### Scenario: No category selected
- **WHEN** no category is selected
- **THEN** every dish belonging to the tenant is displayed

### Requirement: Dishes are displayed as cards with their core fields
Each dish SHALL be displayed as a card showing its name, description, price, weight in grams, and
image, with no pagination applied to the list.

#### Scenario: A dish's fields are all visible
- **WHEN** the menu page displays a dish
- **THEN** that dish's card shows its name, description, price, weight, and image

### Requirement: Unavailable dishes are visually marked, not hidden
A dish marked unavailable SHALL still appear in the list, visually distinguished from available
dishes, rather than being omitted.

#### Scenario: An unavailable dish is shown with a visual indicator
- **WHEN** the menu page displays a dish whose availability flag is false
- **THEN** that dish's card is visually marked as unavailable and still appears in the list
