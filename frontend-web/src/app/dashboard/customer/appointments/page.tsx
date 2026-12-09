'use client';

import Link from 'next/link';
import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CalendarDays, Clock } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage, formatDate, formatTime } from '@/lib/format';
import { Appointment, AppointmentStatus, Salon } from '@/types/api';

const STATUS_LABEL: Record<number, { text: string; className: string }> = {
    [AppointmentStatus.Draft]: { text: 'Bozza', className: 'bg-slate-100 text-slate-600' },
    [AppointmentStatus.Confirmed]: { text: 'Confermata', className: 'bg-emerald-50 text-emerald-700' },
    [AppointmentStatus.Completed]: { text: 'Completata', className: 'bg-slate-100 text-slate-600' },
    [AppointmentStatus.Cancelled]: { text: 'Annullata', className: 'bg-red-50 text-red-700' },
    [AppointmentStatus.NoShow]: { text: 'Non presentato', className: 'bg-amber-50 text-amber-700' },
};

export default function MyAppointmentsPage() {
    const queryClient = useQueryClient();
    const [message, setMessage] = useState<{ type: 'ok' | 'error'; text: string } | null>(null);

    const { data: appointments = [], isLoading } = useQuery<Appointment[]>({
        queryKey: ['my-appointments'],
        queryFn: async () => (await apiClient.get('/appointments')).data,
    });

    // Servono nome e fuso orario del salone per mostrare gli orari corretti
    const { data: salons = [] } = useQuery<Salon[]>({
        queryKey: ['salons'],
        queryFn: async () => (await apiClient.get('/salons')).data,
    });
    const salonById = new Map(salons.map((s) => [s.id, s]));

    const cancelMutation = useMutation({
        mutationFn: async (id: string) =>
            apiClient.patch(`/appointments/${id}/status`, { status: AppointmentStatus.Cancelled, reason: 'Annullata dal cliente' }),
        onSuccess: () => {
            setMessage({ type: 'ok', text: 'Prenotazione annullata.' });
            queryClient.invalidateQueries({ queryKey: ['my-appointments'] });
            queryClient.invalidateQueries({ queryKey: ['availability'] });
        },
        onError: (error) => setMessage({ type: 'error', text: apiErrorMessage(error, 'Impossibile annullare la prenotazione.') }),
    });

    const startOf = (a: Appointment) => Math.min(...a.items.map((i) => new Date(i.startUtc).getTime()));
    const [now] = useState(() => Date.now());
    const isActive = (a: Appointment) => a.status === AppointmentStatus.Confirmed || a.status === AppointmentStatus.Draft;

    const upcoming = appointments.filter((a) => isActive(a) && startOf(a) >= now).sort((a, b) => startOf(a) - startOf(b));
    const past = appointments.filter((a) => !(isActive(a) && startOf(a) >= now)).sort((a, b) => startOf(b) - startOf(a));

    const renderCard = (a: Appointment, canCancel: boolean) => {
        const tz = salonById.get(a.salonId)?.timeZoneId || 'Europe/Rome';
        const first = [...a.items].sort((x, y) => x.startUtc.localeCompare(y.startUtc))[0];
        const last = [...a.items].sort((x, y) => y.endUtc.localeCompare(x.endUtc))[0];
        const status = STATUS_LABEL[a.status] ?? STATUS_LABEL[AppointmentStatus.Draft];

        return (
            <div key={a.id} className="p-4 border border-slate-200 rounded-lg bg-white">
                <div className="flex items-start justify-between gap-3">
                    <div>
                        <p className="font-medium text-slate-900 capitalize">{formatDate(first.startUtc, tz)}</p>
                        <p className="text-xs text-slate-500 flex items-center gap-1 mt-0.5">
                            <Clock className="w-3.5 h-3.5" /> {formatTime(first.startUtc, tz)}–{formatTime(last.endUtc, tz)}
                            {salonById.get(a.salonId) && <span> · {salonById.get(a.salonId)!.name}</span>}
                        </p>
                    </div>
                    <span className={`text-[11px] font-medium px-2 py-1 rounded-full ${status.className}`}>{status.text}</span>
                </div>
                <ul className="mt-3 text-sm text-slate-700 space-y-0.5">
                    {a.items.map((i) => (
                        <li key={i.id}>
                            {i.serviceName} <span className="text-slate-400">con {i.operatorName}</span>
                        </li>
                    ))}
                </ul>
                <div className="mt-3 flex items-center justify-between">
                    <span className="text-sm font-semibold text-slate-900">{a.totalPrice.toFixed(2)} €</span>
                    {canCancel && (
                        <button
                            type="button"
                            disabled={cancelMutation.isPending}
                            onClick={() => {
                                setMessage(null);
                                if (window.confirm('Vuoi annullare questa prenotazione?')) cancelMutation.mutate(a.id);
                            }}
                            className="text-xs font-medium text-red-600 hover:underline disabled:opacity-60"
                        >
                            Annulla prenotazione
                        </button>
                    )}
                </div>
            </div>
        );
    };

    return (
        <div className="max-w-3xl mx-auto p-6">
            <div className="flex items-center justify-between mb-6">
                <div>
                    <h1 className="text-2xl font-bold text-slate-900 flex items-center gap-2">
                        <CalendarDays className="w-6 h-6 text-violet-600" /> Le mie prenotazioni
                    </h1>
                    <p className="text-sm text-slate-500">Prossimi appuntamenti e storico.</p>
                </div>
                <Link href="/booking" className="bg-violet-600 hover:bg-violet-700 text-white text-sm font-medium px-4 py-2.5 rounded-lg">
                    Nuova prenotazione
                </Link>
            </div>

            {message && (
                <p
                    role={message.type === 'error' ? 'alert' : 'status'}
                    className={`mb-4 p-3 rounded-lg text-xs border ${message.type === 'error' ? 'bg-red-50 border-red-200 text-red-700' : 'bg-emerald-50 border-emerald-200 text-emerald-800'}`}
                >
                    {message.text}
                </p>
            )}

            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}

            {!isLoading && appointments.length === 0 && (
                <p className="text-sm text-slate-500">Non hai ancora nessuna prenotazione.</p>
            )}

            {upcoming.length > 0 && (
                <section className="mb-8">
                    <h2 className="text-sm font-semibold text-slate-700 mb-3">Prossime</h2>
                    <div className="space-y-3">{upcoming.map((a) => renderCard(a, true))}</div>
                </section>
            )}

            {past.length > 0 && (
                <section>
                    <h2 className="text-sm font-semibold text-slate-700 mb-3">Storico</h2>
                    <div className="space-y-3 opacity-90">{past.map((a) => renderCard(a, false))}</div>
                </section>
            )}
        </div>
    );
}
