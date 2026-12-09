import type { UserRoleAssignment } from "./auth";

declare module "next-auth" {
    interface User {
        id?: string;
        roles?: UserRoleAssignment[];
        role?: string;
    }

    interface Session {
        /** Token API a breve scadenza (15 min), rigenerato automaticamente. */
        accessToken?: string;
        user: {
            id?: string;
            roles?: UserRoleAssignment[];
            role?: string;
            /** Utente disattivato dall'amministratore. */
            blocked?: boolean;
            name?: string | null;
            email?: string | null;
            image?: string | null;
        };
    }
}

// In next-auth v5 il tipo JWT usato nelle callback arriva da @auth/core: va esteso li'.
declare module "@auth/core/jwt" {
    interface JWT {
        id?: string;
        roles?: UserRoleAssignment[];
        role?: string;
        blocked?: boolean;
        accessToken?: string;
        accessTokenExp?: number;
        profileSyncedAt?: number;
    }
}
