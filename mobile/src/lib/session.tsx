import { createContext, ReactNode, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { useQueryClient } from '@tanstack/react-query';
import { api, clearTokens, errorMessage, loadTokens, saveTokens, setSessionLostHandler } from '@/lib/api';
import { Profile } from '@/types';

type Status = 'loading' | 'signedOut' | 'signedIn';

interface LoginResponse {
    accessToken: string;
    refreshToken: string;
    user: Profile;
}

interface SessionValue {
    status: Status;
    user: Profile | null;
    signIn: (provider: 'google' | 'apple', idToken: string, firstName?: string | null, lastName?: string | null) => Promise<void>;
    signOut: () => Promise<void>;
    deleteAccount: () => Promise<void>;
    updateUser: (user: Profile) => void;
}

const SessionContext = createContext<SessionValue | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
    const queryClient = useQueryClient();
    const [status, setStatus] = useState<Status>('loading');
    const [user, setUser] = useState<Profile | null>(null);

    const reset = useCallback(async () => {
        await clearTokens();
        queryClient.clear();
        setUser(null);
        setStatus('signedOut');
    }, [queryClient]);

    // All'avvio: se c'è una sessione salvata la si riprende (il token si rinnova da solo)
    useEffect(() => {
        let cancelled = false;
        (async () => {
            try {
                if (!(await loadTokens())) return !cancelled && setStatus('signedOut');
                const me = await api<Profile>('/users/me');
                if (cancelled) return;
                if (!me.isActive) return void (await reset());
                setUser(me);
                setStatus('signedIn');
            } catch (e) {
                if (!cancelled) {
                    // 401 = sessione finita; altro (es. rete assente all'avvio) = si mostra l'accesso senza cancellare i token
                    if ((e as { status?: number }).status === 401) await clearTokens();
                    setStatus('signedOut');
                }
            }
        })();
        return () => { cancelled = true; };
    }, [reset]);

    useEffect(() => {
        setSessionLostHandler(() => { void reset(); });
        return () => setSessionLostHandler(null);
    }, [reset]);

    const signIn: SessionValue['signIn'] = useCallback(async (provider, idToken, firstName, lastName) => {
        const data = await api<LoginResponse>('/auth/mobile/login', {
            method: 'POST',
            auth: false,
            body: { provider, idToken, firstName, lastName },
        });

        // L'app è per i clienti: un account solo "staff" usa il backoffice sul sito
        if (!data.user.roles.some((r) => r.roleName === 'Customer')) {
            throw new Error('Questa app è riservata ai clienti. Per gestire il salone usa il sito web.');
        }

        await saveTokens(data.accessToken, data.refreshToken);
        setUser(data.user);
        setStatus('signedIn');
    }, []);

    const deleteAccount = useCallback(async () => {
        await api('/users/me', { method: 'DELETE' });
        await reset();
    }, [reset]);

    const value = useMemo<SessionValue>(
        () => ({ status, user, signIn, signOut: reset, deleteAccount, updateUser: setUser }),
        [status, user, signIn, reset, deleteAccount]
    );

    return <SessionContext.Provider value={value}>{children}</SessionContext.Provider>;
}

export function useSession(): SessionValue {
    const ctx = useContext(SessionContext);
    if (!ctx) throw new Error('useSession va usato dentro SessionProvider');
    return ctx;
}

export { errorMessage };
