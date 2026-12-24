# user-profile Specification

## Purpose

Lets a signed-in user see and maintain their own account details — their name and phone number
alongside the email and role they signed in with — and gives account-scoped areas such as order
history a place to live as they arrive.

## Requirements

### Requirement: A user has optional personal details
A user SHALL carry a first name, last name, and phone number, each optional. A user created by
registration SHALL have none of them set, and registration SHALL NOT ask for them.

#### Scenario: Newly registered user
- **WHEN** a user registers with only an email and password
- **THEN** the account is created with no first name, last name, or phone number set

#### Scenario: Partially filled details
- **WHEN** a user saves a first name but leaves last name and phone number empty
- **THEN** the first name is stored and the other two remain unset, without the save being rejected

### Requirement: A signed-in user can read their own profile
An authenticated request for the caller's own profile SHALL return that user's email, role, first
name, last name, and phone number. An unauthenticated request SHALL be rejected.

#### Scenario: Authenticated read
- **WHEN** a signed-in user requests their own profile
- **THEN** the response contains their email, their role, and whichever of first name, last name,
  and phone number are set

#### Scenario: Unauthenticated read
- **WHEN** a caller with no valid access token requests the profile endpoint
- **THEN** the request is rejected as unauthorized and no profile data is returned

### Requirement: A signed-in user can update their own personal details
An authenticated profile update SHALL replace the caller's first name, last name, and phone number
with the submitted values and return the updated profile. Submitting an empty value for a field
SHALL clear it.

#### Scenario: Updating details
- **WHEN** a signed-in user submits a new first name, last name, and phone number
- **THEN** the update is stored and the response reflects the submitted values

#### Scenario: Clearing a previously set field
- **WHEN** a signed-in user submits an empty value for a field that currently has one
- **THEN** that field is cleared and the response shows it as unset

#### Scenario: Update persists across sessions
- **WHEN** a user updates their details, signs out, and signs back in
- **THEN** reading their profile returns the updated values

#### Scenario: Unauthenticated update
- **WHEN** a caller with no valid access token submits a profile update
- **THEN** the request is rejected as unauthorized and nothing is changed

### Requirement: Email and role are not editable through the profile
A profile update SHALL NOT change the caller's email address or role, regardless of what the
submitted payload contains.

#### Scenario: Update attempts to change email or role
- **WHEN** a signed-in user submits a profile update that includes a different email address or a
  different role
- **THEN** the stored email and role are unchanged and the response reports the original values

### Requirement: A profile is reachable only by its owner, within its own tenant
Profile reads and updates SHALL act only on the account identified by the caller's own access
token, and SHALL NOT expose or modify any other user's profile, in the same tenant or another.

#### Scenario: Caller receives only their own profile
- **WHEN** two users in the same tenant each read their profile
- **THEN** each receives their own details and neither can see the other's

#### Scenario: Token from another tenant
- **WHEN** a request carries an access token issued for a user in a different tenant than the one
  the request resolves to
- **THEN** no profile from the resolved tenant is returned or modified

### Requirement: The profile page presents User Info and History of orders as tabs
The profile page SHALL present its content as two tabs, User Info and History of orders, with User
Info shown first.

#### Scenario: Viewing the profile page
- **WHEN** a signed-in user opens the profile page
- **THEN** a User Info tab and a History of orders tab are both present, with User Info selected

### Requirement: The User Info tab shows and edits the user's details
The User Info tab SHALL show the user's current first name, last name, and phone number as
editable fields, show their email and role as read-only, and let them save their changes.

#### Scenario: Opening the tab
- **WHEN** a signed-in user whose profile has a first name, last name, and phone number opens the
  User Info tab
- **THEN** those values are shown in editable fields, and the email and role are shown read-only

#### Scenario: Saving changes
- **WHEN** a user edits one or more of the editable fields and saves
- **THEN** the changes are persisted and the tab shows the saved values

#### Scenario: Email and role cannot be edited
- **WHEN** a user views the User Info tab
- **THEN** the email and role are presented in a form that cannot be edited or submitted

### Requirement: The History of orders tab presents the user's real order history
The History of orders tab SHALL show the signed-in user's actual order history, rather than
placeholder content.

#### Scenario: Viewing the History of orders tab
- **WHEN** a signed-in user selects the History of orders tab
- **THEN** the tab shows their actual order history (or that they have none yet), not placeholder
  content
