import { UserRoleAssignment } from "./auth";

export interface UserProfile {
    id: string;
    email: string;
    firstName: string;
    lastName: string;
    salonId: string | null;
    isActive: boolean;
    roles: UserRoleAssignment[];
}
