import { Alert, RefreshControl, ScrollView, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { errorMessage } from '@/lib/session';
import { euro, formatDate, formatTime } from '@/lib/format';
import { Appointment, AppointmentStatus, Salon } from '@/types';
import { Button, Card, Empty, Loading, Notice, SectionTitle, Title, colors } from '@/ui';

const STATUS: Record<number, { text: string; color: string }> = {
    [AppointmentStatus.Draft]: { text: 'Bozza', color: colors.muted },
    [AppointmentStatus.Confirmed]: { text: 'Confermata', color: colors.ok },
    [AppointmentStatus.Completed]: { text: 'Completata', color: colors.muted },
    [AppointmentStatus.Cancelled]: { text: 'Annullata', color: colors.danger },
    [AppointmentStatus.NoShow]: { text: 'Non presentato', color: '#b45309' },
};

export default function AppointmentsScreen() {
    const qc = useQueryClient();
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const appointments = useQuery<Appointment[]>({ queryKey: ['my-appointments'], queryFn: () => api('/appointments') });
    const salons = useQuery<Salon[]>({ queryKey: ['salons'], queryFn: () => api('/salons', { auth: false }) });

    const cancel = useMutation({
        mutationFn: (id: string) => api(`/appointments/${id}/status`, { method: 'PATCH', body: { status: AppointmentStatus.Cancelled, reason: 'Annullata dal cliente' } }),
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Prenotazione annullata.' });
            void qc.invalidateQueries({ queryKey: ['my-appointments'] });
        },
        // Oltre il limite del salone il server risponde con un messaggio chiaro (es. "fino a 24 ore prima... contatta il salone")
        onError: (e) => setMessage({ kind: 'error', text: errorMessage(e, 'Impossibile annullare la prenotazione.') }),
    });

    const confirmCancel = (id: string) =>
        Alert.alert('Annullare la prenotazione?', 'Lo slot tornerà disponibile per altri clienti.', [
            { text: 'Mantieni', style: 'cancel' },
            { text: 'Annulla prenotazione', style: 'destructive', onPress: () => { setMessage(null); cancel.mutate(id); } },
        ]);

    const startOf = (a: Appointment) => Math.min(...a.items.map((i) => Date.parse(i.startUtc)));
    const now = Date.now();
    const active = (a: Appointment) => a.status === AppointmentStatus.Confirmed || a.status === AppointmentStatus.Draft;
    const list = appointments.data ?? [];
    const upcoming = list.filter((a) => active(a) && startOf(a) >= now).sort((a, b) => startOf(a) - startOf(b));
    const past = list.filter((a) => !(active(a) && startOf(a) >= now)).sort((a, b) => startOf(b) - startOf(a));

    const card = (a: Appointment, canCancel: boolean) => {
        const salon = salons.data?.find((s) => s.id === a.salonId);
        const tz = salon?.timeZoneId || 'Europe/Rome';
        const first = [...a.items].sort((x, y) => x.startUtc.localeCompare(y.startUtc))[0];
        const last = [...a.items].sort((x, y) => y.endUtc.localeCompare(x.endUtc))[0];
        const st = STATUS[a.status] ?? STATUS[AppointmentStatus.Draft];
        return (
            <Card key={a.id}>
                <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                    <Text style={{ fontSize: 16, fontWeight: '700', color: colors.text, textTransform: 'capitalize', flexShrink: 1 }}>{formatDate(first.startUtc, tz)}</Text>
                    <Text style={{ fontSize: 12, fontWeight: '700', color: st.color }}>{st.text}</Text>
                </View>
                <Text style={{ fontSize: 14, color: colors.text, marginTop: 2 }}>
                    {formatTime(first.startUtc, tz)}–{formatTime(last.endUtc, tz)}{salon ? ` · ${salon.name}` : ''}
                </Text>
                <Text style={{ fontSize: 13, color: colors.muted, marginTop: 6 }}>{a.items.map((i) => `${i.serviceName} (${i.operatorName})`).join(', ')}</Text>
                <Text style={{ fontSize: 15, fontWeight: '700', color: colors.text, marginTop: 6 }}>{euro(a.totalPrice)}</Text>
                {canCancel && <View style={{ marginTop: 8 }}><Button title="Annulla prenotazione" variant="danger" loading={cancel.isPending && cancel.variables === a.id} onPress={() => confirmCancel(a.id)} /></View>}
            </Card>
        );
    };

    return (
        <SafeAreaView style={{ flex: 1, backgroundColor: colors.bg }} edges={['top']}>
            <ScrollView contentContainerStyle={{ padding: 20, paddingBottom: 40 }} refreshControl={<RefreshControl refreshing={appointments.isRefetching} onRefresh={() => void appointments.refetch()} />}>
                <Title>Le tue prenotazioni</Title>
                {message && <View style={{ marginTop: 12 }}><Notice kind={message.kind} text={message.text} /></View>}
                {appointments.isLoading && <Loading />}
                {appointments.isError && <Notice kind="error" text="Non riesco a caricare le prenotazioni. Trascina verso il basso per riprovare." />}
                {!appointments.isLoading && list.length === 0 && <Empty text="Non hai ancora prenotazioni." />}
                {upcoming.length > 0 && <><SectionTitle>Prossime</SectionTitle>{upcoming.map((a) => card(a, true))}</>}
                {past.length > 0 && <><SectionTitle>Storico</SectionTitle>{past.map((a) => card(a, false))}</>}
            </ScrollView>
        </SafeAreaView>
    );
}
