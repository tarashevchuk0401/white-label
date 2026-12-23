# responsive-layout Specification

## Purpose

Ensures the application's pages render usably at viewport widths as narrow as 320px, with no
content overflowing the viewport except within containers that are deliberately scrollable.

## Requirements

### Requirement: No unintended horizontal overflow at a 320px viewport
Every page SHALL render with no horizontal overflow of the viewport at a width of 320px, except
within a container explicitly designated as horizontally scrollable.

#### Scenario: Public menu page at 320px
- **WHEN** the menu page is viewed at a 320px viewport width
- **THEN** no element overflows the viewport horizontally

#### Scenario: Admin configuration page at 320px
- **WHEN** the admin configuration page is viewed at a 320px viewport width
- **THEN** no element overflows the viewport horizontally, except within the Categories/Dishes tables' own scroll containers

### Requirement: Admin tables scroll horizontally within their own container at narrow widths
The Categories and Dishes tables SHALL remain fully present with all their columns, scrolling
horizontally within their own container rather than being redesigned or losing columns, when the
viewport is too narrow to show them in full.

#### Scenario: Dishes table at 320px
- **WHEN** the Dishes table is viewed at a 320px viewport width
- **THEN** all of its columns are present and reachable by scrolling horizontally within the table's own container, and the rest of the page does not scroll horizontally

### Requirement: Toolbar tenant name truncates instead of overflowing
When the tenant's name is too long to fit the toolbar's available space, it SHALL be truncated with
an ellipsis rather than causing the toolbar to overflow the viewport.

#### Scenario: Long tenant name on a narrow viewport
- **WHEN** the current tenant's name is long enough to exceed the toolbar's available width at a narrow viewport
- **THEN** the name is truncated with an ellipsis and the toolbar does not overflow the viewport

### Requirement: Dialogs lay out their fields with consistent spacing
Each create/update dialog (category, dish) SHALL lay out its fields with consistent, non-overlapping
spacing between them.

#### Scenario: Dish dialog field layout
- **WHEN** the create or edit dish dialog is open
- **THEN** its fields are laid out one below another with visible, consistent spacing between them
