import { UserRoleAssignment } from "./auth";

export interface UserProfile {
    id: string;
    email: string;
    firstName: string;
    lastName: string;
    phoneNumber?: string | null;
    isActive: boolean;
    roles: UserRoleAssignment[];
}
