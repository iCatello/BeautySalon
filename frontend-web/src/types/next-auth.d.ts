import { UserRoleAssignment } from "./types/auth";

declare module "next-auth" {
    interface User {
        id?: string;
        roles?: UserRoleAssignment[];
        role?: string;
    }

    interface Session {
        accessToken?: string;
        user: {
            id?: string;
            roles?: UserRoleAssignment[];
            role?: string;
            name?: string | null;
            email?: string | null;
            image?: string | null;
        };
    }
}

declare module "next-auth/jwt" {
    interface JWT {
        id?: string;
        roles?: UserRoleAssignment[];
        role?: string;
    }
}
