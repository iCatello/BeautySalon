'use client';

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SessionProvider, useSession } from 'next-auth/react';
import type { Session } from 'next-auth';
import { useLayoutEffect, useState, ReactNode } from 'react';
import { setAuthToken } from '@/lib/api-client';

// Passa il token API della sessione al client axios PRIMA che le query dei componenti figli partano.
function AuthTokenBridge({ children }: { children: ReactNode }) {
    const { data: session } = useSession();
    useLayoutEffect(() => {
        setAuthToken(session?.accessToken);
    }, [session?.accessToken]);
    return <>{children}</>;
}

export default function Providers({ children, session }: { children: ReactNode; session: Session | null }) {
    const [queryClient] = useState(
        () =>
            new QueryClient({
                defaultOptions: {
                    queries: {
                        staleTime: 1000 * 30, // Dati validi per 30 secondi
                        refetchOnWindowFocus: false,
                    },
                },
            })
    );

    return (
        // Il token API dura 15 minuti: la sessione viene riletta ogni 5 minuti per rinnovarlo.
        <SessionProvider session={session} refetchInterval={5 * 60}>
            <AuthTokenBridge>
                <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
            </AuthTokenBridge>
        </SessionProvider>
    );
}
