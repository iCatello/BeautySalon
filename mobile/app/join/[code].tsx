import { useEffect, useRef } from 'react';
import { Text, View } from 'react-native';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { errorMessage } from '@/lib/session';
import { Button, Card, Loading, Notice, Screen, colors } from '@/ui';

export default function JoinSalonScreen() {
    const { code } = useLocalSearchParams<{ code: string }>();
    const router = useRouter();
    const qc = useQueryClient();
    const started = useRef(false);

    const join = useMutation({
        mutationFn: () => api<{ salonId: string; salonName: string }>(`/salons/join/${code}`, { method: 'POST' }),
        onSuccess: () => void qc.invalidateQueries({ queryKey: ['my-salons'] }),
    });

    // Una sola iscrizione per apertura della schermata
    useEffect(() => {
        if (code && !started.current) {
            started.current = true;
            join.mutate();
        }
    }, [code, join]);

    return (
        <Screen>
            <View style={{ minHeight: 300, justifyContent: 'center' }}>
                {join.isPending && <Loading />}

                {join.isSuccess && (
                    <Card>
                        <Text style={{ fontSize: 20, fontWeight: '700', color: colors.text }}>Salone aggiunto ✓</Text>
                        <Text style={{ fontSize: 15, color: colors.muted, marginVertical: 8 }}>
                            Ora {join.data.salonName} fa parte dei tuoi saloni.
                        </Text>
                        <Button title="Prenota ora" onPress={() => router.replace(`/book/${join.data.salonId}`)} />
                        <Button title="Vai alla home" variant="secondary" onPress={() => router.replace('/')} />
                    </Card>
                )}

                {join.isError && (
                    <>
                        <Notice kind="error" text={errorMessage(join.error, 'Non è stato possibile aggiungere il salone.')} />
                        <Button title="Riprova" onPress={() => join.mutate()} />
                        <Button title="Inserisci un altro codice" variant="secondary" onPress={() => router.replace('/join')} />
                    </>
                )}
            </View>
        </Screen>
    );
}
