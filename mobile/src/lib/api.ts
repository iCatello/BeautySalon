import * as SecureStore from 'expo-secure-store';
import { API_URL } from '@/config';

const ACCESS_KEY = 'bs.access';
const REFRESH_KEY = 'bs.refresh';

let accessToken: string | null = null;
let refreshToken: string | null = null;
let refreshing: Promise<boolean> | null = null;
let onSessionLost: (() => void) | null = null;

export class ApiError extends Error {
    status: number;
    constructor(status: number, message: string) {
        super(message);
        this.status = status;
    }
}

/** Chiamato quando il rinnovo del token fallisce: l'app torna alla schermata di accesso. */
export function setSessionLostHandler(handler: (() => void) | null) {
    onSessionLost = handler;
}

export async function loadTokens(): Promise<boolean> {
    accessToken = await SecureStore.getItemAsync(ACCESS_KEY);
    refreshToken = await SecureStore.getItemAsync(REFRESH_KEY);
    return !!refreshToken;
}

export async function saveTokens(access: string, refresh: string) {
    accessToken = access;
    refreshToken = refresh;
    await SecureStore.setItemAsync(ACCESS_KEY, access);
    await SecureStore.setItemAsync(REFRESH_KEY, refresh);
}

export async function clearTokens() {
    accessToken = null;
    refreshToken = null;
    await SecureStore.deleteItemAsync(ACCESS_KEY);
    await SecureStore.deleteItemAsync(REFRESH_KEY);
}

// Una sola richiesta di rinnovo alla volta, anche se molte chiamate ricevono 401 insieme
function refreshSession(): Promise<boolean> {
    if (!refreshToken) return Promise.resolve(false);
    if (!refreshing) {
        refreshing = (async () => {
            try {
                const res = await fetch(`${API_URL}/auth/mobile/refresh`, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ refreshToken }),
                });
                if (!res.ok) {
                    // 401/403: la sessione non è più valida. Altri errori (es. 429, 5xx): si riprova più tardi senza disconnettere.
                    if (res.status === 401 || res.status === 403) await clearTokens();
                    return false;
                }
                const data = (await res.json()) as { accessToken: string; refreshToken: string };
                await saveTokens(data.accessToken, data.refreshToken);
                return true;
            } catch {
                return false; // rete assente: non si disconnette l'utente
            } finally {
                refreshing = null;
            }
        })();
    }
    return refreshing;
}

interface Options {
    method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
    body?: unknown;
    /** false per gli endpoint pubblici o di accesso */
    auth?: boolean;
}

export async function api<T = unknown>(path: string, { method = 'GET', body, auth = true }: Options = {}): Promise<T> {
    const send = () =>
        fetch(`${API_URL}${path}`, {
            method,
            headers: {
                'Content-Type': 'application/json',
                ...(auth && accessToken ? { Authorization: `Bearer ${accessToken}` } : {}),
            },
            body: body === undefined ? undefined : JSON.stringify(body),
        });

    let res: Response;
    try {
        res = await send();
        if (res.status === 401 && auth && (await refreshSession())) res = await send();
    } catch {
        throw new ApiError(0, 'Impossibile contattare il server. Controlla la connessione e riprova.');
    }

    if (res.status === 401 && auth) {
        // Se i token sono stati cancellati la sessione è davvero finita; con rete assente restano e si riprova
        if (!refreshToken) onSessionLost?.();
        throw new ApiError(401, 'Sessione scaduta. Accedi di nuovo.');
    }

    const text = await res.text();
    let data: unknown = undefined;
    if (text) {
        try {
            data = JSON.parse(text);
        } catch {
            data = text;
        }
    }

    if (!res.ok) {
        const message =
            typeof data === 'string' && data.trim()
                ? data
                : (data as { title?: string } | undefined)?.title || 'Operazione non riuscita. Riprova.';
        throw new ApiError(res.status, message);
    }

    return data as T;
}

export function errorMessage(error: unknown, fallback = 'Operazione non riuscita. Riprova.'): string {
    return error instanceof Error && error.message ? error.message : fallback;
}
