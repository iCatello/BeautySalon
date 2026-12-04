export type AppRole = "Admin" | "SalonAdmin" | "Operator" | "Customer";

export interface UserRoleAssignment {
    roleName: AppRole;
    salonId: string | null;
}

export interface UserSessionProfile {
    id: string;
    email: string;
    name?: string | null;
    roles: UserRoleAssignment[];
    role?: string;
}
