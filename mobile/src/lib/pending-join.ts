// Codice salone letto da un link/QR prima del login: si completa l'iscrizione dopo l'accesso.
let pending: string | null = null;
export const setPendingJoin = (code: string | null) => { pending = code; };
export const takePendingJoin = (): string | null => { const c = pending; pending = null; return c; };

/** Estrae il codice salone da un URL ".../join/<codice>" oppure da un codice nudo. */
export function parseJoinCode(raw: string): string | null {
    const text = raw.trim();
    const fromUrl = text.match(/\/join\/([A-Za-z0-9_-]{4,64})(?:[/?#]|$)/);
    if (fromUrl) return fromUrl[1];
    return /^[A-Za-z0-9_-]{4,64}$/.test(text) ? text : null;
}
