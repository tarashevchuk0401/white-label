# Menu Admin Management Specification

## Purpose

Lets an admin manage a tenant's menu categories and dishes — viewing existing data in a table and
creating, updating, and deleting items — directly in the admin configuration page, against the
already-existing Menu API.

## Requirements

### Requirement: Menu tab provides sub-navigation between Categories and Dishes
The Menu tab SHALL provide a way to switch between a Categories view and a Dishes view, showing
exactly one of the two at a time.

#### Scenario: Switching to Dishes
- **WHEN** an admin on the Categories view switches to Dishes
- **THEN** the Dishes view is shown and the Categories view is not

#### Scenario: Switching back to Categories
- **WHEN** an admin on the Dishes view switches to Categories
- **THEN** the Categories view is shown and the Dishes view is not

### Requirement: Categories view lists the tenant's existing categories in a table
The Categories view SHALL display every one of the current tenant's menu categories in a table.

#### Scenario: Existing categories are listed
- **WHEN** an admin opens the Categories view for a tenant with one or more menu categories
- **THEN** every one of that tenant's categories appears in the table

### Requirement: Admin can create a menu category
The Categories view SHALL let an admin create a new menu category by providing a name in a dialog.

#### Scenario: Creating a category
- **WHEN** an admin submits a name in the create-category dialog
- **THEN** a new category with that name is created and appears in the Categories table

### Requirement: Admin can rename an existing menu category
The Categories view SHALL let an admin rename an existing menu category through the same dialog
used for creation, pre-filled with its current name.

#### Scenario: Renaming a category
- **WHEN** an admin edits an existing category's name in the dialog and submits it
- **THEN** that category's name is updated in the Categories table

### Requirement: Deleting a category warns about dishes it will also delete
Deleting a menu category SHALL require the admin to confirm first, and that confirmation SHALL
state how many dishes belong to that category, since deleting it also deletes them.

#### Scenario: Deleting a category that has dishes
- **WHEN** an admin attempts to delete a category that has one or more dishes
- **THEN** the confirmation states the number of dishes that will also be deleted

#### Scenario: Deleting a category that has no dishes
- **WHEN** an admin attempts to delete a category that has no dishes
- **THEN** the confirmation does not warn about any dishes being deleted

#### Scenario: Confirming the delete
- **WHEN** an admin confirms deleting a category
- **THEN** the category and any dishes that belonged to it no longer appear in their respective tables

#### Scenario: Canceling the delete
- **WHEN** an admin dismisses the delete confirmation without confirming
- **THEN** the category and its dishes are unchanged

### Requirement: Dishes view lists the tenant's existing dishes in a table
The Dishes view SHALL display every one of the current tenant's dishes in a table, including which
category each belongs to.

#### Scenario: Existing dishes are listed
- **WHEN** an admin opens the Dishes view for a tenant with one or more dishes
- **THEN** every one of that tenant's dishes appears in the table, showing its category

### Requirement: Admin can create a dish
The Dishes view SHALL let an admin create a new dish in a dialog, specifying its category, name,
description, price, availability, image URL, and weight in grams.

#### Scenario: Creating a dish
- **WHEN** an admin submits a category, name, price, and weight (and optionally description,
  availability, and image URL) in the create-dish dialog
- **THEN** a new dish with those values is created and appears in the Dishes table

### Requirement: Admin can update a dish, including moving it between categories
The Dishes view SHALL let an admin update an existing dish's fields, including reassigning it to a
different category, through the same dialog used for creation, pre-filled with its current values.

#### Scenario: Updating a dish's fields
- **WHEN** an admin edits an existing dish's values in the dialog and submits it
- **THEN** the dish's values are updated in the Dishes table

#### Scenario: Moving a dish to a different category
- **WHEN** an admin changes an existing dish's category in the dialog and submits it
- **THEN** the dish is shown under its new category in the Dishes table

### Requirement: Admin can delete a dish
The Dishes view SHALL let an admin delete an existing dish, after confirmation.

#### Scenario: Deleting a dish
- **WHEN** an admin confirms deleting an existing dish
- **THEN** the dish no longer appears in the Dishes table

#### Scenario: Canceling the delete
- **WHEN** an admin dismisses the delete confirmation without confirming
- **THEN** the dish is unchanged
