import crypto from "crypto";

/**
 * Firma (solo lato server) il token con cui il frontend si presenta all'API .NET.
 * Il token prova SOLO l'identità (email verificata da Google tramite NextAuth):
 * ruoli e permessi li decide il backend leggendo il database.
 *
 * Il segreto è OBBLIGATORIO e non ha valori di ripiego.
 */
const MIN_SECRET_LENGTH = 32;
export const BACKEND_TOKEN_TTL_SECONDS = 15 * 60;

function getSecret(): string {
    const secret = process.env.BACKEND_JWT_SECRET;
    if (!secret || secret.length < MIN_SECRET_LENGTH) {
        throw new Error(
            "BACKEND_JWT_SECRET mancante o troppo corto (minimo 32 caratteri). " +
                "Deve coincidere con Jwt__Secret del backend ed essere diverso da AUTH_SECRET."
        );
    }
    return secret;
}

export interface SignedBackendToken {
    token: string;
    /** Scadenza in secondi UNIX. */
    exp: number;
}

export function signBackendJwt(identity: { email: string; name?: string | null }): SignedBackendToken {
    const secret = getSecret();
    const now = Math.floor(Date.now() / 1000);
    const exp = now + BACKEND_TOKEN_TTL_SECONDS;

    const header = Buffer.from(JSON.stringify({ alg: "HS256", typ: "JWT" })).toString("base64url");
    const body = Buffer.from(
        JSON.stringify({
            sub: identity.email,
            email: identity.email,
            name: identity.name ?? undefined,
            iss: "beauty-salon-frontend",
            aud: "beauty-salon-api",
            iat: now,
            exp,
        })
    ).toString("base64url");

    const signature = crypto.createHmac("sha256", secret).update(`${header}.${body}`).digest("base64url");

    return { token: `${header}.${body}.${signature}`, exp };
}
