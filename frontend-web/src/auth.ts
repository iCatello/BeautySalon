import NextAuth from "next-auth";
import Google from "next-auth/providers/google";
import { signBackendJwt } from "@/lib/backend-jwt";
import { syncUserProfile } from "@/lib/api-client";
import type { AppRole, UserRoleAssignment } from "@/types/auth";

// Ogni quanto si rilegge il profilo/ruoli dal backend (un cambio di ruolo vale entro questo intervallo)
const PROFILE_REFRESH_SECONDS = 5 * 60;
// Il token API viene rigenerato quando mancano meno di questi secondi alla scadenza
const TOKEN_REFRESH_MARGIN_SECONDS = 5 * 60;

const ROLE_PRIORITY: AppRole[] = ["Admin", "SalonAdmin", "Operator", "Customer"];

function pickMainRole(roles: UserRoleAssignment[]): string {
    for (const r of ROLE_PRIORITY) {
        if (roles.some((x) => x.roleName === r)) return r;
    }
    return "Customer";
}

export const { handlers, signIn, signOut, auth } = NextAuth({
    providers: [Google],
    session: { strategy: "jwt", maxAge: 60 * 60 * 24 * 7 },
    pages: { signIn: "/login" },
    callbacks: {
        async jwt({ token, user, profile, trigger }) {
            if (!token.email) return token;

            const now = Math.floor(Date.now() / 1000);

            // 1. Token per l'API: breve durata, rigenerato in automatico
            if (!token.accessToken || !token.accessTokenExp || token.accessTokenExp - now < TOKEN_REFRESH_MARGIN_SECONDS) {
                const signed = signBackendJwt({ email: token.email, name: token.name });
                token.accessToken = signed.token;
                token.accessTokenExp = signed.exp;
            }

            // 2. Profilo e ruoli dal backend: al login, su richiesta e poi periodicamente (non a ogni chiamata)
            const mustSync =
                !!user ||
                trigger === "update" ||
                !token.profileSyncedAt ||
                now - token.profileSyncedAt > PROFILE_REFRESH_SECONDS;

            if (mustSync) {
                const fullName = (token.name || user?.name || "").trim();
                const parts = fullName.split(" ");
                const firstName = (profile?.given_name as string | undefined) ?? (parts[0] || "");
                const lastName = (profile?.family_name as string | undefined) ?? (parts.slice(1).join(" ") || "");

                const synced = await syncUserProfile(token.accessToken as string, firstName, lastName);
                if (synced) {
                    token.id = synced.id;
                    token.roles = synced.roles ?? [];
                    token.role = pickMainRole(token.roles);
                    token.blocked = synced.isActive === false;
                    token.profileSyncedAt = now;
                } else if (!token.roles) {
                    // Backend non raggiungibile al primo accesso: nessun permesso finché non si riesce a sincronizzare.
                    token.roles = [];
                    token.role = "Customer";
                    token.blocked = false;
                }
            }

            return token;
        },
        async session({ session, token }) {
            if (session.user) {
                session.user.id = (token.id as string) || "";
                session.user.roles = token.roles ?? [];
                session.user.role = (token.role as string) || "Customer";
                session.user.blocked = token.blocked === true;
            }
            session.accessToken = (token.accessToken as string) || "";
            return session;
        },
    },
});
