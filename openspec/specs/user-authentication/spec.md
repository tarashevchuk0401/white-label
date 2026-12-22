# User Authentication Specification

## Purpose

Defines how a tenant's end users register, authenticate, and are authorized by role, including
the case-insensitive email matching and single-role-per-user model this change introduces.

## Requirements

### Requirement: Email-based registration
Registering a user SHALL create an account scoped to the tenant resolved for the request, with a
password and an email address that is unique within that tenant.

#### Scenario: Successful registration
- **WHEN** a client submits `POST /api/auth/register` with an email and password for a resolvable
  tenant, and no user with that email already exists in that tenant
- **THEN** the system creates the user, assigns it the default `Member` role, and responds `201`
  with the new user's id and email

#### Scenario: Duplicate email within the same tenant
- **WHEN** a client registers with an email that already belongs to another user in the same
  tenant, in any combination of letter casing
- **THEN** the system rejects the request as a validation failure and does not create a second
  user

### Requirement: Case-insensitive email matching
Email addresses SHALL be matched case-insensitively for both uniqueness checks and lookups
(registration, login), while the originally-submitted casing need not be preserved in storage.

#### Scenario: Login with different casing than registration
- **WHEN** a user registered with `Jane@Example.com` and later logs in with `jane@example.com`
  (or any other casing of the same address)
- **THEN** the system finds the account and proceeds with password verification normally

### Requirement: Password-based login
Logging in SHALL authenticate a user by email and password and, on success, issue a short-lived
access token and a rotating refresh token.

#### Scenario: Valid credentials
- **WHEN** a client submits `POST /api/auth/login` with an email and password matching an
  existing, non-locked-out user in the resolved tenant
- **THEN** the system responds `200` with an access token and sets a refresh-token cookie

#### Scenario: Invalid credentials
- **WHEN** a client submits a login with an email that does not exist in the resolved tenant, or
  a password that does not match an existing user
- **THEN** the system responds `401` and does not reveal whether the email exists

### Requirement: Failed-login lockout
After repeated failed login attempts for the same account, the system SHALL temporarily reject
further login attempts for that account even if a subsequent password is correct.

#### Scenario: Lockout after repeated failures
- **WHEN** a client submits 5 consecutive failed login attempts for the same account within the
  lockout window
- **THEN** the system locks the account for 5 minutes, and a login attempt with the correct
  password during that window still responds `401`

### Requirement: Single role per user
Each user SHALL have exactly one role, either `Member` or `Admin`. New users default to `Member`.
A user's role is included as a claim in their access token and used to gate role-restricted
endpoints.

#### Scenario: Default role on registration
- **WHEN** a new user registers
- **THEN** the created user's role is `Member`

#### Scenario: Role-restricted endpoint
- **WHEN** a user whose role is `Member` calls an endpoint restricted to the `Admin` role
- **THEN** the system responds `403`

### Requirement: Refresh-token rotation and reuse detection
A refresh token SHALL be single-use: exchanging it issues a new access token and a new refresh
token, and invalidates the one presented. Presenting an already-exchanged refresh token SHALL
revoke the rest of that token's chain.

#### Scenario: Normal refresh
- **WHEN** a client calls `POST /api/auth/refresh` with a valid, unexpired, not-yet-used refresh
  token
- **THEN** the system responds with a new access token and sets a new refresh-token cookie, and
  the previous refresh token no longer works

#### Scenario: Reused refresh token
- **WHEN** a client calls `POST /api/auth/refresh` with a refresh token that was already
  exchanged for a newer one
- **THEN** the system responds `401`, revokes every token descended from that chain, and a
  subsequent refresh with the newer token also fails

### Requirement: Logout revokes the active session
Logging out SHALL revoke the refresh-token chain tied to the caller's current session.

#### Scenario: Logout revokes refresh
- **WHEN** an authenticated client calls `POST /api/auth/logout` with an active refresh-token
  cookie
- **THEN** the system revokes that refresh token and a subsequent refresh with it responds `401`
