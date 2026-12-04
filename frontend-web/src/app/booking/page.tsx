'use client';

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { apiClient } from '@/lib/api-client';
import { Salon, Service, AvailableSlot } from '@/types/api';
import { format } from 'date-fns';
import { it } from 'date-fns/locale';
import { Calendar, Clock, CheckCircle2 } from 'lucide-react';

export default function BookingPage() {
    const [selectedSalonId, setSelectedSalonId] = useState<string>('');
    const [selectedServices, setSelectedServices] = useState<string[]>([]);
    const [selectedDate, setSelectedDate] = useState<string>(format(new Date(), 'yyyy-MM-dd'));
    const [selectedSlot, setSelectedSlot] = useState<AvailableSlot | null>(null);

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

    const toggleService = (id: string) => {
        setSelectedServices(prev =>
            prev.includes(id) ? prev.filter(s => s !== id) : [...prev, id]
        );
        setSelectedSlot(null);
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
                                min={format(new Date(), 'yyyy-MM-dd')}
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

                    {isLoadingSlots && <p className="text-xs text-slate-400">Calcolo disponibilità in corso...</p>}

                    {!isLoadingSlots && slots.length === 0 && selectedServices.length > 0 && (
                        <p className="text-xs text-slate-500 italic">Nessuno slot disponibile per i criteri selezionati.</p>
                    )}

                    <div className="grid grid-cols-2 gap-2 max-h-80 overflow-y-auto pr-1">
                        {slots.map((slot, index) => {
                            const timeLabel = format(new Date(slot.startUtc), 'HH:mm');
                            const isSelected = selectedSlot?.startUtc === slot.startUtc && selectedSlot?.operatorId === slot.operatorId;

                            return (
                                <button
                                    key={`${slot.operatorId}-${index}`}
                                    onClick={() => setSelectedSlot(slot)}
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
                            <p className="text-xs text-slate-500">Operatore: {selectedSlot.operatorName}</p>
                            <p className="text-xs text-slate-500">Totale: {selectedSlot.totalPrice.toFixed(2)} €</p>
                            <button
                                onClick={() => alert(`Slot selezionato: ${selectedSlot.startUtc} con ${selectedSlot.operatorName}`)}
                                className="w-full mt-4 bg-slate-900 hover:bg-slate-800 text-white font-medium py-2.5 rounded-lg text-xs transition-colors"
                            >
                                Completa Prenotazione
                            </button>
                        </div>
                    )}
                </div>
            </div>
        </div>
    );
}