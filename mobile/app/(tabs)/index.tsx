import { useEffect } from 'react';
import { RefreshControl, ScrollView, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useRouter } from 'expo-router';
import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { useSession } from '@/lib/session';
import { takePendingJoin } from '@/lib/pending-join';
import { formatDate, formatTime } from '@/lib/format';
import { Appointment, AppointmentStatus, MySalon, Salon } from '@/types';
import { Button, Card, Empty, Loading, Notice, SectionTitle, Subtitle, Title, colors } from '@/ui';

export default function HomeScreen() {
    const router = useRouter();
    const { user } = useSession();

    // Link o QR aperto prima di accedere: si completa l'iscrizione appena si è dentro
    useEffect(() => {
        const code = takePendingJoin();
        if (code) router.push(`/join/${code}`);
    }, [router]);

    const salons = useQuery<MySalon[]>({ queryKey: ['my-salons'], queryFn: () => api('/customers/me/salons') });
    const appointments = useQuery<Appointment[]>({ queryKey: ['my-appointments'], queryFn: () => api('/appointments') });
    const allSalons = useQuery<Salon[]>({ queryKey: ['salons'], queryFn: () => api('/salons', { auth: false }) });

    const tzOf = (salonId: string) => allSalons.data?.find((s) => s.id === salonId)?.timeZoneId || 'Europe/Rome';
    const nameOf = (salonId: string) => allSalons.data?.find((s) => s.id === salonId)?.name ?? '';

    const startOf = (a: Appointment) => Math.min(...a.items.map((i) => Date.parse(i.startUtc)));
    const next = (appointments.data ?? [])
        .filter((a) => (a.status === AppointmentStatus.Confirmed || a.status === AppointmentStatus.Draft) && startOf(a) >= Date.now())
        .sort((a, b) => startOf(a) - startOf(b))[0];

    const refreshing = salons.isRefetching || appointments.isRefetching;
    const refetch = () => { void salons.refetch(); void appointments.refetch(); };

    return (
        <SafeAreaView style={{ flex: 1, backgroundColor: colors.bg }} edges={['top']}>
            <ScrollView contentContainerStyle={{ padding: 20, paddingBottom: 40 }} refreshControl={<RefreshControl refreshing={refreshing} onRefresh={refetch} />}>
                <Title>Ciao{user?.firstName ? `, ${user.firstName}` : ''} 👋</Title>
                <Subtitle>Cosa vuoi fare oggi?</Subtitle>

                <SectionTitle>Il tuo prossimo appuntamento</SectionTitle>
                {appointments.isLoading ? (
                    <Loading />
                ) : next ? (
                    <Card>
                        <Text style={{ fontSize: 16, fontWeight: '700', color: colors.text, textTransform: 'capitalize' }}>
                            {formatDate(next.items[0].startUtc, tzOf(next.salonId))}
                        </Text>
                        <Text style={{ fontSize: 15, color: colors.text, marginTop: 2 }}>
                            ore {formatTime(next.items[0].startUtc, tzOf(next.salonId))} · {nameOf(next.salonId)}
                        </Text>
                        <Text style={{ fontSize: 13, color: colors.muted, marginTop: 6 }}>{next.items.map((i) => i.serviceName).join(', ')}</Text>
                    </Card>
                ) : (
                    <Empty text="Nessun appuntamento in programma." />
                )}

                <SectionTitle>I tuoi saloni</SectionTitle>
                {salons.isError && <Notice kind="error" text="Non riesco a caricare i saloni. Trascina verso il basso per riprovare." />}
                {salons.isLoading && <Loading />}
                {salons.data?.length === 0 && (
                    <Empty text="Non hai ancora nessun salone. Inquadra il QR code che trovi in negozio per aggiungerne uno." />
                )}
                {salons.data?.map((s) => (
                    <Card key={s.salonId}>
                        <Text style={{ fontSize: 17, fontWeight: '700', color: colors.text }}>{s.name}</Text>
                        <Text style={{ fontSize: 13, color: colors.muted, marginBottom: 10 }}>{s.address}{s.city ? `, ${s.city}` : ''}</Text>
                        <Button title="Prenota" onPress={() => router.push(`/book/${s.salonId}`)} accessibilityLabel={`Prenota da ${s.name}`} />
                    </Card>
                ))}

                <View style={{ marginTop: 8 }}>
                    <Button title="Aggiungi un salone con il QR" variant="secondary" onPress={() => router.push('/join')} />
                </View>
            </ScrollView>
        </SafeAreaView>
    );
}
