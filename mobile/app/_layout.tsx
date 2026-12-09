import { useState } from 'react';
import { ActivityIndicator, View } from 'react-native';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { SessionProvider, useSession } from '@/lib/session';
import { colors } from '@/ui';

function Gate() {
    const { status } = useSession();

    if (status === 'loading') {
        return (
            <View style={{ flex: 1, alignItems: 'center', justifyContent: 'center', backgroundColor: colors.bg }}>
                <ActivityIndicator color={colors.primary} size="large" />
            </View>
        );
    }

    // Le schermate dell'area cliente non sono raggiungibili senza accesso (e viceversa)
    return (
        <Stack screenOptions={{ headerTintColor: colors.primary }}>
            <Stack.Protected guard={status === 'signedIn'}>
                <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
                <Stack.Screen name="book/[salonId]" options={{ title: 'Prenota' }} />
                <Stack.Screen name="join/index" options={{ title: 'Aggiungi salone' }} />
                <Stack.Screen name="join/[code]" options={{ title: 'Aggiungi salone' }} />
            </Stack.Protected>
            <Stack.Protected guard={status === 'signedOut'}>
                <Stack.Screen name="login" options={{ headerShown: false }} />
            </Stack.Protected>
        </Stack>
    );
}

export default function RootLayout() {
    const [client] = useState(
        () => new QueryClient({ defaultOptions: { queries: { staleTime: 30_000, retry: 1 } } })
    );

    return (
        <QueryClientProvider client={client}>
            <SessionProvider>
                <StatusBar style="dark" />
                <Gate />
            </SessionProvider>
        </QueryClientProvider>
    );
}
