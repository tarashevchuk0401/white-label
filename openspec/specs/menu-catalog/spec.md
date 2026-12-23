# Menu Catalog Specification

## Purpose

Lets a tenant's admin manage that tenant's menu: organize dishes into named categories and
maintain each dish's price, availability, description, image, and weight through a CRUD API.

## Requirements

### Requirement: Admin can create menu categories
An authenticated admin SHALL be able to create a menu category for their tenant by supplying a
name. The created category SHALL belong to the admin's current tenant.

#### Scenario: Admin creates a category
- **WHEN** an admin submits a category name
- **THEN** the system creates a new menu category owned by the admin's tenant and returns it with a generated id

### Requirement: Anyone can view menu categories
Any caller, authenticated or not, SHALL be able to retrieve the list of the resolved tenant's menu
categories, and a single category by id. No admin role or authentication is required to read.

#### Scenario: Listing categories
- **WHEN** any caller requests the list of menu categories
- **THEN** the system returns every menu category belonging to the tenant resolved for the request

#### Scenario: Fetching a category that does not exist for this tenant
- **WHEN** a caller requests a category id that does not belong to the resolved tenant
- **THEN** the system responds as if the category does not exist

### Requirement: Admin can update a menu category
An authenticated admin SHALL be able to rename an existing menu category belonging to their
tenant.

#### Scenario: Admin renames a category
- **WHEN** an admin submits a new name for an existing category belonging to their tenant
- **THEN** the system updates that category's name and returns the updated category

### Requirement: Admin can delete a menu category, cascading to its dishes
An authenticated admin SHALL be able to delete a menu category belonging to their tenant. Deleting
a category SHALL also delete every dish that belongs to it.

#### Scenario: Deleting an empty category
- **WHEN** an admin deletes a category that contains no dishes
- **THEN** the system removes the category

#### Scenario: Deleting a category that still contains dishes
- **WHEN** an admin deletes a category that still contains one or more dishes
- **THEN** the system removes the category and every dish that belonged to it

### Requirement: Admin can create a dish within a category
An authenticated admin SHALL be able to create a dish belonging to an existing menu category owned
by their tenant, specifying name, description, price, availability flag, image URL, and weight in
grams.

#### Scenario: Admin creates a dish in an existing category
- **WHEN** an admin submits a dish's name, description, price, availability flag, image URL, and weight in grams for a category that belongs to their tenant
- **THEN** the system creates the dish under that category and returns it with a generated id

#### Scenario: Admin attempts to create a dish in a category that does not belong to their tenant
- **WHEN** an admin submits a dish referencing a category id that does not belong to their tenant
- **THEN** the system rejects the creation and no dish is created

### Requirement: Dish image URL defaults to a seeded placeholder when not provided
When a dish is created without an image URL, the system SHALL assign a default placeholder image
URL deterministically derived from the dish, instead of leaving the field empty.

#### Scenario: Creating a dish without an image URL
- **WHEN** an admin creates a dish without supplying an image URL
- **THEN** the system assigns a default placeholder image URL to the dish

#### Scenario: Creating a dish with an explicit image URL
- **WHEN** an admin creates a dish supplying an image URL
- **THEN** the system stores the supplied image URL unchanged

### Requirement: Anyone can view dishes, optionally filtered by category
Any caller, authenticated or not, SHALL be able to retrieve the list of the resolved tenant's
dishes, optionally narrowed to one category, and a single dish by id. No admin role or
authentication is required to read.

#### Scenario: Listing all dishes for the tenant
- **WHEN** any caller requests the list of dishes without specifying a category
- **THEN** the system returns every dish belonging to the tenant resolved for the request

#### Scenario: Listing dishes filtered by category
- **WHEN** any caller requests the list of dishes for a specific category belonging to the resolved tenant
- **THEN** the system returns only the dishes belonging to that category

### Requirement: Admin can update a dish, including moving it between categories
An authenticated admin SHALL be able to update any of a dish's fields — name, description, price,
availability flag, image URL, weight in grams, and the category it belongs to — as long as any new
category referenced belongs to the same tenant.

#### Scenario: Admin updates a dish's fields
- **WHEN** an admin submits updated values for an existing dish belonging to their tenant
- **THEN** the system saves the updated values and returns the updated dish

#### Scenario: Admin moves a dish to a different category
- **WHEN** an admin updates a dish to reference a different category that belongs to the same tenant
- **THEN** the system reassigns the dish to that category

#### Scenario: Admin attempts to move a dish to a category belonging to another tenant
- **WHEN** an admin updates a dish to reference a category that does not belong to their tenant
- **THEN** the system rejects the update and the dish's category is unchanged

### Requirement: Admin can delete a dish
An authenticated admin SHALL be able to delete any dish belonging to their tenant.

#### Scenario: Admin deletes a dish
- **WHEN** an admin deletes an existing dish belonging to their tenant
- **THEN** the system removes the dish

### Requirement: Menu catalog endpoints and data are tenant-scoped
All menu category and dish endpoints SHALL be reachable only for a tenant that has the menu
catalog capability enabled, and SHALL only ever expose or modify data belonging to the tenant
resolved for the request, for every read and for every write a caller is otherwise authorized to
make (see "Menu catalog writes require an authenticated admin" for the authorization check itself).

#### Scenario: Reading with the capability disabled
- **WHEN** any caller requests a menu catalog read endpoint for a tenant that does not have the menu catalog capability enabled
- **THEN** the system responds as if the endpoint does not exist

#### Scenario: An authenticated admin writing with the capability disabled
- **WHEN** an authenticated admin attempts to create, update, or delete a menu category or dish for a tenant that does not have the menu catalog capability enabled
- **THEN** the system responds as if the endpoint does not exist

#### Scenario: Cross-tenant data isolation
- **WHEN** any caller requests menu categories or dishes
- **THEN** the system never returns categories or dishes belonging to a tenant other than the one resolved for the request

### Requirement: Menu catalog writes require an authenticated admin
Creating, updating, or deleting a menu category or dish SHALL require an authenticated caller with
the admin role. Reading the catalog SHALL NOT require this.

#### Scenario: Unauthenticated write attempt
- **WHEN** an unauthenticated caller attempts to create, update, or delete a menu category or dish
- **THEN** the system denies the request

#### Scenario: Non-admin authenticated write attempt
- **WHEN** an authenticated user without the admin role attempts to create, update, or delete a menu category or dish
- **THEN** the system denies the request
