import { UserRoleAssignment, AppRole } from "@/types/auth";

export function hasRole(roles: UserRoleAssignment[] = [], targetRole: AppRole): boolean {
    return roles.some((r) => r.roleName === targetRole);
}

export function isSystemAdmin(roles: UserRoleAssignment[] = []): boolean {
    return hasRole(roles, "Admin");
}

export function getManagedSalons(roles: UserRoleAssignment[] = []): string[] {
    return roles
        .filter((r) => (r.roleName === "SalonAdmin" || r.roleName === "Operator") && r.salonId)
        .map((r) => r.salonId as string);
}