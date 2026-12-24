// Mirrors the backend's ProfileResponse/UpdateProfileRequest exactly
// (backend/src/Modules/Identity/Contracts.cs).

export interface Profile {
  id: string;
  email: string;
  role: string;
  firstName: string | null;
  lastName: string | null;
  phoneNumber: string | null;
}

/** Email and role are deliberately absent — this endpoint cannot be asked to change them. */
export interface ProfileUpdate {
  firstName: string | null;
  lastName: string | null;
  phoneNumber: string | null;
}
