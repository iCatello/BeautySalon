import { useMemo, useState } from 'react';
import { Alert, ScrollView, Text, View, Pressable } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { useLocalSearchParams, useRouter } from 'expo-router';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { errorMessage } from '@/lib/session';
import { euro, formatDate, formatShortDate, formatTime, todayInZone } from '@/lib/format';
import { addDays } from '@/lib/zoned-time';
import { SalonDetail, Service, Slot } from '@/types';
import { Button, Card, Chip, Empty, Loading, Notice, SectionTitle, Subtitle, Title, colors } from '@/ui';

export default function BookScreen() {
    const { salonId } = useLocalSearchParams<{ salonId: string }>();
    const router = useRouter();
    const qc = useQueryClient();

    const salon = useQuery<SalonDetail>({ queryKey: ['salon', salonId], queryFn: () => api(`/salons/${salonId}`, { auth: false }) });
    const services = useQuery<Service[]>({ queryKey: ['services', salonId], queryFn: () => api(`/services?salonId=${salonId}`) });

    const tz = salon.data?.timeZoneId || 'Europe/Rome';
    const [selected, setSelected] = useState<string[]>([]); // l'ordine di scelta è l'ordine di esecuzione
    const [pickedDay, setPickedDay] = useState<string | null>(null);
    const [operatorId, setOperatorId] = useState<string | null>(null);
    const [pickedSlot, setPickedSlot] = useState<Slot | null>(null);
    const [error, setError] = useState<string | null>(null);

    const days = useMemo(() => {
        const today = todayInZone(tz);
        const count = Math.max(1, Math.min(salon.data?.maxAdvanceDays ?? 14, 21));
        return Array.from({ length: count }, (_, i) => addDays(today, i));
    }, [tz, salon.data?.maxAdvanceDays]);
    const day = pickedDay ?? days[0];

    const slotsQuery = useQuery<Slot[]>({
        queryKey: ['slots', salonId, day, selected.join(',')],
        enabled: selected.length > 0 && !!salon.data,
        queryFn: () => api('/availability/slots', { method: 'POST', auth: false, body: { salonId, date: day, serviceIds: selected, operatorId: null } }),
    });

    const allSlots = slotsQuery.data ?? [];
    const operators = Array.from(new Map(allSlots.map((s) => [s.operatorId, s.operatorName])).entries());
    // Senza preferenza sull'operatore si mostra una volta sola ogni orario
    const shown = (operatorId ? allSlots.filter((s) => s.operatorId === operatorId) : allSlots).filter(
        (s, i, arr) => arr.findIndex((x) => x.startUtc === s.startUtc) === i
    );
    // Se lo slot scelto sparisce dopo un aggiornamento (preso da altri) la scelta decade
    const slot = pickedSlot && shown.some((s) => s.startUtc === pickedSlot.startUtc) ? pickedSlot : null;

    const chosenServices = selected.map((id) => services.data?.find((s) => s.id === id)).filter((s): s is Service => !!s);

    const toggle = (id: string) => {
        setSelected((cur) => (cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id]));
        setPickedSlot(null);
        setError(null);
    };

    const book = useMutation({
        mutationFn: (s: Slot) =>
            api('/appointments', {
                method: 'POST',
                body: { salonId, startUtc: s.startUtc, items: selected.map((serviceId) => ({ serviceId, operatorId: s.operatorId })) },
            }),
        onSuccess: (_d, s) => {
            void qc.invalidateQueries({ queryKey: ['my-appointments'] });
            void qc.invalidateQueries({ queryKey: ['slots'] });
            Alert.alert('Prenotazione confermata ✓', `${formatDate(s.startUtc, tz)} alle ${formatTime(s.startUtc, tz)}`, [
                { text: 'OK', onPress: () => router.replace('/appointments') },
            ]);
        },
        onError: (e) => {
            // Es. 409: lo slot è stato appena occupato da un altro cliente
            setError(errorMessage(e, 'Non è stato possibile completare la prenotazione.'));
            setPickedSlot(null);
            void slotsQuery.refetch();
        },
    });

    return (
        <SafeAreaView style={{ flex: 1, backgroundColor: colors.bg }} edges={['left', 'right', 'bottom']}>
            <ScrollView contentContainerStyle={{ padding: 20, paddingBottom: 40 }} keyboardShouldPersistTaps="handled">
                {salon.isLoading ? <Loading /> : (
                    <>
                        <Title>{salon.data?.name ?? 'Prenota'}</Title>
                        <Subtitle>{salon.data ? `${salon.data.address}, ${salon.data.city}` : ''}</Subtitle>
                    </>
                )}
                {salon.isError && <Notice kind="error" text="Non riesco a caricare il salone. Riprova più tardi." />}

                <SectionTitle>1. Scegli i servizi</SectionTitle>
                {services.isLoading && <Loading />}
                {services.data?.length === 0 && <Empty text="Questo salone non ha ancora servizi prenotabili." />}
                {services.data?.map((s) => {
                    const on = selected.includes(s.id);
                    return (
                        <Pressable key={s.id} accessibilityRole="checkbox" accessibilityState={{ checked: on }} accessibilityLabel={`${s.name}, ${s.defaultDurationMinutes} minuti, ${euro(s.defaultPrice)}`} onPress={() => toggle(s.id)}>
                            <Card style={{ borderColor: on ? colors.primary : colors.border, borderWidth: on ? 2 : 1, marginBottom: 8 }}>
                                <View style={{ flexDirection: 'row', justifyContent: 'space-between' }}>
                                    <Text style={{ fontSize: 16, fontWeight: '600', color: colors.text, flexShrink: 1 }}>{on ? '✓ ' : ''}{s.name}</Text>
                                    <Text style={{ fontSize: 15, fontWeight: '700', color: colors.text }}>{euro(s.defaultPrice)}</Text>
                                </View>
                                <Text style={{ fontSize: 13, color: colors.muted, marginTop: 2 }}>{s.defaultDurationMinutes} min{s.description ? ` · ${s.description}` : ''}</Text>
                            </Card>
                        </Pressable>
                    );
                })}

                {selected.length > 0 && (
                    <>
                        <SectionTitle>2. Scegli il giorno</SectionTitle>
                        <ScrollView horizontal showsHorizontalScrollIndicator={false}>
                            {days.map((d) => (
                                <Chip key={d} label={formatShortDate(d)} selected={d === day} onPress={() => { setPickedDay(d); setPickedSlot(null); setError(null); }} />
                            ))}
                        </ScrollView>

                        {operators.length > 1 && (
                            <>
                                <SectionTitle>Operatore</SectionTitle>
                                <View style={{ flexDirection: 'row', flexWrap: 'wrap' }}>
                                    <Chip label="Chiunque" selected={!operatorId} onPress={() => { setOperatorId(null); setPickedSlot(null); }} />
                                    {operators.map(([id, name]) => (
                                        <Chip key={id} label={name} selected={operatorId === id} onPress={() => { setOperatorId(id); setPickedSlot(null); }} />
                                    ))}
                                </View>
                            </>
                        )}

                        <SectionTitle>3. Scegli l&apos;orario</SectionTitle>
                        {slotsQuery.isLoading && <Loading />}
                        {slotsQuery.isError && <Notice kind="error" text="Non riesco a caricare gli orari. Riprova." />}
                        {slotsQuery.isSuccess && shown.length === 0 && <Empty text="Nessun orario disponibile in questo giorno. Prova con un altro giorno." />}
                        <View style={{ flexDirection: 'row', flexWrap: 'wrap' }}>
                            {shown.map((s) => (
                                <Chip key={`${s.startUtc}-${s.operatorId}`} label={formatTime(s.startUtc, tz)} selected={slot?.startUtc === s.startUtc} onPress={() => { setPickedSlot(s); setError(null); }} />
                            ))}
                        </View>
                    </>
                )}

                {error && <View style={{ marginTop: 12 }}><Notice kind="error" text={error} /></View>}

                {slot && (
                    <>
                        <SectionTitle>Riepilogo</SectionTitle>
                        <Card>
                            <Text style={{ fontSize: 16, fontWeight: '700', color: colors.text, textTransform: 'capitalize' }}>{formatDate(slot.startUtc, tz)}</Text>
                            <Text style={{ fontSize: 15, color: colors.text }}>{formatTime(slot.startUtc, tz)}–{formatTime(slot.endUtc, tz)} · con {slot.operatorName}</Text>
                            <Text style={{ fontSize: 13, color: colors.muted, marginVertical: 6 }}>{chosenServices.map((s) => s.name).join(', ')}</Text>
                            <Text style={{ fontSize: 18, fontWeight: '800', color: colors.text }}>{euro(slot.totalPrice)}</Text>
                            {salon.data && salon.data.freeCancellationHours > 0 && (
                                <Text style={{ fontSize: 12, color: colors.muted, marginTop: 6 }}>Puoi annullare gratuitamente fino a {salon.data.freeCancellationHours} ore prima.</Text>
                            )}
                        </Card>
                        <Button title="Conferma prenotazione" loading={book.isPending} onPress={() => { setError(null); book.mutate(slot); }} />
                    </>
                )}
            </ScrollView>
        </SafeAreaView>
    );
}
