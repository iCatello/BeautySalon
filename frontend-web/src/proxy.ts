import { NextResponse } from "next/server";
import { auth } from "@/auth";
import type { UserRoleAssignment } from "@/types/auth";

/**
 * Protezione delle rotte (RF-AUTH-08). Controllo "ottimistico" per reindirizzare subito chi non
 * ha accesso: l'autorizzazione vera resta nel backend, che legge i ruoli dal database a ogni richiesta.
 */
function hasAnyRole(roles: UserRoleAssignment[] | undefined, allowed: string[]): boolean {
    return (roles ?? []).some((r) => allowed.includes(r.roleName));
}

const ROLE_RULES: Array<{ path: string; roles: string[] }> = [
    { path: "/dashboard/admin", roles: ["Admin"] },
    { path: "/dashboard/salon", roles: ["Admin", "SalonAdmin"] },
    { path: "/dashboard/operator", roles: ["Admin", "SalonAdmin", "Operator"] },
];

export const proxy = auth((req) => {
    const { pathname, search, origin } = req.nextUrl;
    const session = req.auth;

    if (!session?.user) {
        const loginUrl = new URL("/login", origin);
        loginUrl.searchParams.set("callbackUrl", pathname + search);
        return NextResponse.redirect(loginUrl);
    }

    if (session.user.blocked) {
        return NextResponse.redirect(new URL("/login?error=blocked", origin));
    }

    const rule = ROLE_RULES.find((r) => pathname === r.path || pathname.startsWith(r.path + "/"));
    if (rule && !hasAnyRole(session.user.roles, rule.roles)) {
        return NextResponse.redirect(new URL("/dashboard", origin));
    }

    return NextResponse.next();
});

export const config = {
    matcher: ["/dashboard/:path*", "/booking/:path*"],
};
