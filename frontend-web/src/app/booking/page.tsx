'use client';

import { useState } from 'react';
import Link from 'next/link';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '@/lib/api-client';
import { Salon, Service, AvailableSlot } from '@/types/api';
import { apiErrorMessage, formatDate, formatTime, todayInZone } from '@/lib/format';
import { Calendar, Clock, CheckCircle2 } from 'lucide-react';

export default function BookingPage() {
    const [selectedSalonId, setSelectedSalonId] = useState<string>('');
    const [selectedServices, setSelectedServices] = useState<string[]>([]);
    const [selectedDate, setSelectedDate] = useState<string>(todayInZone());
    const [selectedSlot, setSelectedSlot] = useState<AvailableSlot | null>(null);
    const [bookingError, setBookingError] = useState<string | null>(null);
    const [confirmed, setConfirmed] = useState<{ startUtc: string; operatorName?: string; total: number } | null>(null);
    const queryClient = useQueryClient();

    // 1. Carica i Saloni
    const { data: salons = [] } = useQuery<Salon[]>({
        queryKey: ['salons'],
        queryFn: async () => (await apiClient.get('/salons')).data,
    });

    // 2. Carica i Servizi del salone selezionato
    const { data: services = [] } = useQuery<Service[]>({
        queryKey: ['services', selectedSalonId],
        queryFn: async () => (await apiClient.get(`/services?salonId=${selectedSalonId}`)).data,
        enabled: !!selectedSalonId,
    });

    // 3. Calcola gli Slot Disponibili tramite l'endpoint .NET
    const { data: slots = [], isLoading: isLoadingSlots } = useQuery<AvailableSlot[]>({
        queryKey: ['availability', selectedSalonId, selectedServices, selectedDate],
        queryFn: async () => {
            const res = await apiClient.post('/availability/slots', {
                salonId: selectedSalonId,
                date: selectedDate,
                serviceIds: selectedServices,
            });
            return res.data;
        },
        enabled: !!selectedSalonId && selectedServices.length > 0 && !!selectedDate,
    });

    const selectedSalon = salons.find(s => s.id === selectedSalonId);
    const salonTz = selectedSalon?.timeZoneId || 'Europe/Rome';

    // 4. Conferma: l'ordine dei servizi e' quello della scelta, lo stesso usato per calcolare gli slot
    const bookMutation = useMutation({
        mutationFn: async (slot: AvailableSlot) =>
            (await apiClient.post('/appointments', {
                salonId: selectedSalonId,
                startUtc: slot.startUtc,
                items: selectedServices.map(serviceId => ({ serviceId, operatorId: slot.operatorId })),
            })).data,
        onSuccess: (_data, slot) => {
            setBookingError(null);
            setConfirmed({ startUtc: slot.startUtc, operatorName: slot.operatorName, total: slot.totalPrice });
            setSelectedSlot(null);
            queryClient.invalidateQueries({ queryKey: ['availability'] });
            queryClient.invalidateQueries({ queryKey: ['my-appointments'] });
        },
        onError: (error) => {
            setBookingError(apiErrorMessage(error, 'Non è stato possibile completare la prenotazione.'));
            setSelectedSlot(null);
            // Lo slot potrebbe essere stato preso da qualcun altro: ricarica gli orari
            queryClient.invalidateQueries({ queryKey: ['availability'] });
        },
    });

    const toggleService = (id: string) => {
        setSelectedServices(prev =>
            prev.includes(id) ? prev.filter(s => s !== id) : [...prev, id]
        );
        setSelectedSlot(null);
        setBookingError(null);
        setConfirmed(null);
    };

    return (
        <div className="max-w-4xl mx-auto py-10 px-4">
            <h1 className="text-3xl font-bold tracking-tight mb-8">Prenota il tuo Trattamento</h1>

            <div className="grid grid-cols-1 md:grid-cols-3 gap-8">
                {/* Colonna Sinistra: Configurazione */}
                <div className="md:col-span-2 space-y-6">
                    {/* Step 1: Salone */}
                    <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm">
                        <label className="block text-sm font-semibold mb-2">1. Seleziona il Salone</label>
                        <select
                            value={selectedSalonId}
                            onChange={e => {
                                setSelectedSalonId(e.target.value);
                                setSelectedServices([]);
                                setSelectedSlot(null);
                            }}
                            className="w-full border border-slate-300 rounded-lg p-2.5 bg-white text-sm"
                        >
                            <option value="">-- Scegli un salone --</option>
                            {salons.map(s => (
                                <option key={s.id} value={s.id}>
                                    {s.name} ({s.city})
                                </option>
                            ))}
                        </select>
                    </div>

                    {/* Step 2: Servizi */}
                    {selectedSalonId && (
                        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm">
                            <label className="block text-sm font-semibold mb-3">2. Scegli i Trattamenti</label>
                            <div className="grid grid-cols-1 gap-3">
                                {services.map(srv => {
                                    const isChecked = selectedServices.includes(srv.id);
                                    return (
                                        <div
                                            key={srv.id}
                                            onClick={() => toggleService(srv.id)}
                                            className={`p-3.5 border rounded-lg cursor-pointer flex justify-between items-center transition-all ${isChecked ? 'border-violet-600 bg-violet-50/50' : 'border-slate-200 hover:border-slate-300'
                                                }`}
                                        >
                                            <div>
                                                <p className="font-medium text-slate-800">{srv.name}</p>
                                                <p className="text-xs text-slate-500 mt-0.5 flex items-center gap-1">
                                                    <Clock className="w-3.5 h-3.5" /> {srv.defaultDurationMinutes} min
                                                </p>
                                            </div>
                                            <span className="font-semibold text-slate-900">{srv.defaultPrice.toFixed(2)} €</span>
                                        </div>
                                    );
                                })}
                            </div>
                        </div>
                    )}

                    {/* Step 3: Data */}
                    {selectedServices.length > 0 && (
                        <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm">
                            <label className="block text-sm font-semibold mb-2">3. Scegli il Giorno</label>
                            <input
                                type="date"
                                value={selectedDate}
                                min={todayInZone(salonTz)}
                                onChange={e => {
                                    setSelectedDate(e.target.value);
                                    setSelectedSlot(null);
                                }}
                                className="w-full border border-slate-300 rounded-lg p-2.5 text-sm"
                            />
                        </div>
                    )}
                </div>

                {/* Colonna Destra: Risultati Slot Disponibili */}
                <div className="bg-white p-5 rounded-xl border border-slate-200 shadow-sm h-fit">
                    <h2 className="text-sm font-semibold mb-4 flex items-center gap-2">
                        <Calendar className="w-4 h-4 text-violet-600" />
                        Orari Disponibili
                    </h2>

                    {confirmed && (
                        <div role="status" className="mb-4 p-3 rounded-lg bg-emerald-50 border border-emerald-200 text-xs text-emerald-800">
                            <p className="font-semibold flex items-center gap-1"><CheckCircle2 className="w-4 h-4" /> Prenotazione confermata</p>
                            <p className="mt-1">{formatDate(confirmed.startUtc, salonTz)} alle {formatTime(confirmed.startUtc, salonTz)}</p>
                            {confirmed.operatorName && <p>con {confirmed.operatorName}</p>}
                            <p>Totale: {confirmed.total.toFixed(2)} €</p>
                            <Link href="/dashboard/customer/appointments" className="inline-block mt-2 font-medium underline">Vai alle mie prenotazioni</Link>
                        </div>
                    )}

                    {bookingError && (
                        <p role="alert" className="mb-4 p-3 rounded-lg bg-red-50 border border-red-200 text-xs text-red-700">{bookingError}</p>
                    )}

                    {isLoadingSlots && <p className="text-xs text-slate-400">Calcolo disponibilità in corso...</p>}

                    {!isLoadingSlots && slots.length === 0 && selectedServices.length > 0 && (
                        <p className="text-xs text-slate-500 italic">Nessuno slot disponibile per i criteri selezionati.</p>
                    )}

                    <div className="grid grid-cols-2 gap-2 max-h-80 overflow-y-auto pr-1">
                        {slots.map((slot, index) => {
                            const timeLabel = formatTime(slot.startUtc, salonTz);
                            const isSelected = selectedSlot?.startUtc === slot.startUtc && selectedSlot?.operatorId === slot.operatorId;

                            return (
                                <button
                                    key={`${slot.operatorId}-${index}`}
                                    onClick={() => { setSelectedSlot(slot); setBookingError(null); setConfirmed(null); }}
                                    className={`p-2 text-xs rounded-md border text-center transition-all ${isSelected
                                            ? 'bg-violet-600 text-white border-violet-600 font-bold'
                                            : 'border-slate-200 hover:border-violet-400'
                                        }`}
                                >
                                    <p className="text-sm">{timeLabel}</p>
                                    <p className="text-[10px] opacity-80 truncate">{slot.operatorName}</p>
                                </button>
                            );
                        })}
                    </div>

                    {selectedSlot && (
                        <div className="mt-6 pt-4 border-t border-slate-100">
                            <div className="flex items-center gap-2 text-emerald-600 font-medium text-xs mb-2">
                                <CheckCircle2 className="w-4 h-4" /> Orario confermabile
                            </div>
                            <p className="text-xs text-slate-500">{formatDate(selectedSlot.startUtc, salonTz)}, ore {formatTime(selectedSlot.startUtc, salonTz)}–{formatTime(selectedSlot.endUtc, salonTz)}</p>
                            <p className="text-xs text-slate-500">Operatore: {selectedSlot.operatorName}</p>
                            <p className="text-xs text-slate-500">Totale: {selectedSlot.totalPrice.toFixed(2)} €</p>
                            <button
                                onClick={() => bookMutation.mutate(selectedSlot)}
                                disabled={bookMutation.isPending}
                                className="w-full mt-4 bg-slate-900 hover:bg-slate-800 disabled:opacity-60 text-white font-medium py-2.5 rounded-lg text-xs transition-colors"
                            >
                                {bookMutation.isPending ? 'Prenotazione in corso...' : 'Completa Prenotazione'}
                            </button>
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
}