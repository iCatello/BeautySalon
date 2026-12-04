import NextAuth from "next-auth";
import Google from "next-auth/providers/google";
import crypto from "crypto";
import { syncUserProfile } from "@/lib/api-client";

function signBackendJwt(payload: Record<string, unknown>): string {
    const secret = process.env.AUTH_SECRET || "dev-fallback-secret-key-at-least-32-chars-long!";
    const header = Buffer.from(JSON.stringify({ alg: "HS256", typ: "JWT" })).toString("base64url");
    const now = Math.floor(Date.now() / 1000);
    const body = Buffer.from(
        JSON.stringify({
            ...payload,
            iss: "beauty-salon-frontend",
            aud: "beauty-salon-api",
            iat: now,
            exp: now + 60 * 60 * 24, // 24 ore
        })
    ).toString("base64url");

    const signature = crypto
        .createHmac("sha256", secret)
        .update(`${header}.${body}`)
        .digest("base64url");

    return `${header}.${body}.${signature}`;
}

export const { handlers, signIn, signOut, auth } = NextAuth({
    providers: [Google],
    callbacks: {
        async jwt({ token, user }) {
            if (token.email) {
                const nameParts = (token.name || user?.name || "").split(" ");
                const firstName = nameParts[0] || "";
                const lastName = nameParts.slice(1).join(" ") || "";

                const profile = await syncUserProfile(token.email, firstName, lastName);
                if (profile) {
                    token.id = profile.id;
                    token.roles = profile.roles;
                    token.role = profile.roles?.[0]?.roleName || "Customer";
                } else {
                    token.roles = [{ roleName: "Customer", salonId: null }];
                    token.role = "Customer";
                }

                const roleNames = (token.roles as Array<{ roleName: string }>).map((r) => r.roleName);
                token.accessToken = signBackendJwt({
                    sub: (token.id as string) || token.email,
                    email: token.email,
                    role: roleNames,
                });
            }
            return token;
        },
        async session({ session, token }) {
            if (session.user) {
                session.user.id = (token.id as string) || "";
                session.user.roles = (token.roles as any) || [];
                session.user.role = (token.role as string) || "Customer";
            }
            session.accessToken = (token.accessToken as string) || "";
            return session;
        },
    },
});
