# Spec Delta

## ADDED Requirements

### Requirement: A successful profile save shows a confirmation toast
Saving the user's profile details successfully SHALL show a success toast.

#### Scenario: Profile saved
- **WHEN** a signed-in user saves their profile details and the request succeeds
- **THEN** a success toast is shown

### Requirement: A failed profile save shows an error popup
A profile save that the server rejects or that fails to reach the server SHALL show an error popup
stating the failure, rather than failing with no visible feedback, and SHALL leave the user's
entered values in the form so they are not lost.

#### Scenario: Profile save request fails
- **WHEN** a signed-in user saves their profile details and the request fails
- **THEN** an error popup is shown stating the save failed, and the form still shows the values
  the user entered

### Requirement: A failed profile load shows an error without blanking the page
Failing to load the user's profile SHALL show a visible error on the User Info tab rather than
silently rendering empty fields.

#### Scenario: Profile load fails
- **WHEN** a signed-in user opens the User Info tab and the profile request fails
- **THEN** a visible error is shown on the tab instead of an empty form presented as the user's
  current details
