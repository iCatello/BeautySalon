'use client';

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { ChevronLeft, ChevronRight, Plus } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { formatDate, formatTime, todayInZone } from '@/lib/format';
import { Appointment, AppointmentItem, AppointmentStatus, OpeningHourRow, Operator } from '@/types/api';
import { inputClass, primaryButton, secondaryButton } from '@/components/ui';
import { useSalon } from '@/components/salon/SalonContext';
import { AppointmentModal, NewAppointmentModal, STATUS_STYLE } from '@/components/salon/AgendaModals';
import { addDays, localDate, localMinutes, minutesToTime, timeToMinutes, weekdayOf, zonedToUtcIso } from '@/lib/zoned-time';

const PX_PER_MIN = 1.1;
const SNAP = 15;

interface Block {
    appointment: Appointment;
    item: AppointmentItem;
    startMin: number;
    endMin: number;
}

export default function AgendaPage() {
    const { salonId, tz } = useSalon();
    const [date, setDate] = useState(() => todayInZone(tz));
    const [showCancelled, setShowCancelled] = useState(false);
    const [selected, setSelected] = useState<Appointment | null>(null);
    const [creating, setCreating] = useState<{ operatorId?: string; time: string } | null>(null);
    // Riga "adesso": calcolata al caricamento della pagina
    const [now] = useState(() => ({ today: todayInZone(tz), minutes: localMinutes(new Date().toISOString(), tz) }));

    const fromUtc = zonedToUtcIso(date, '00:00', tz);
    const toUtc = zonedToUtcIso(addDays(date, 1), '00:00', tz);

    const { data: operators = [] } = useQuery<Operator[]>({
        queryKey: ['operators', salonId],
        queryFn: async () => (await apiClient.get(`/operators?salonId=${salonId}`)).data,
        enabled: !!salonId,
    });

    const { data: hours = [] } = useQuery<OpeningHourRow[]>({
        queryKey: ['opening-hours', salonId],
        queryFn: async () => (await apiClient.get(`/salons/${salonId}/opening-hours`)).data,
        enabled: !!salonId,
    });

    const { data: appointments = [], isLoading } = useQuery<Appointment[]>({
        queryKey: ['agenda', salonId, date],
        queryFn: async () => (await apiClient.get(`/appointments?salonId=${salonId}&fromUtc=${encodeURIComponent(fromUtc)}&toUtc=${encodeURIComponent(toUtc)}`)).data,
        enabled: !!salonId,
    });

    // Un appuntamento che inizia nel giorno scelto (nel fuso del salone)
    const blocks: Block[] = appointments
        .filter((a) => showCancelled || a.status !== AppointmentStatus.Cancelled)
        .flatMap((a) =>
            a.items
                .filter((i) => localDate(i.startUtc, tz) === date)
                .map((i) => {
                    const startMin = localMinutes(i.startUtc, tz);
                    const endMin = Math.min(24 * 60, startMin + Math.max(1, Math.round((Date.parse(i.endUtc) - Date.parse(i.startUtc)) / 60000)));
                    return { appointment: a, item: i, startMin, endMin };
                })
        );

    // Orario visibile: apertura del salone, esteso se serve agli appuntamenti del giorno
    const dayHours = hours.filter((h) => h.dayOfWeek === weekdayOf(date));
    const open = dayHours.length ? Math.min(...dayHours.map((h) => timeToMinutes(h.openTime))) : 8 * 60;
    const close = dayHours.length ? Math.max(...dayHours.map((h) => timeToMinutes(h.closeTime))) : 20 * 60;
    const startMin = Math.floor(Math.min(open, ...blocks.map((b) => b.startMin)) / 60) * 60;
    const endMin = Math.min(24 * 60, Math.ceil(Math.max(close, ...blocks.map((b) => b.endMin)) / 60) * 60);
    const height = (endMin - startMin) * PX_PER_MIN;
    const hourMarks = Array.from({ length: Math.floor((endMin - startMin) / 60) + 1 }, (_, i) => startMin + i * 60);

    // Colonne: operatori attivi + eventuali operatori disattivati con appuntamenti nel giorno
    const columns = operators.filter((o) => o.isActive).map((o) => ({ id: o.id, name: `${o.firstName} ${o.lastName}` }));
    for (const b of blocks) {
        if (!columns.some((c) => c.id === b.item.operatorId)) columns.push({ id: b.item.operatorId, name: b.item.operatorName });
    }

    const onColumnClick = (e: React.MouseEvent<HTMLDivElement>, operatorId: string) => {
        const rect = e.currentTarget.getBoundingClientRect();
        const minute = startMin + Math.floor((e.clientY - rect.top) / PX_PER_MIN / SNAP) * SNAP;
        setCreating({ operatorId, time: minutesToTime(Math.max(0, minute)) });
    };

    return (
        <div>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
                <div className="flex items-center gap-2">
                    <button type="button" aria-label="Giorno precedente" onClick={() => setDate(addDays(date, -1))} className={`${secondaryButton} !px-2`}><ChevronLeft className="h-4 w-4" /></button>
                    <input type="date" aria-label="Giorno" value={date} onChange={(e) => e.target.value && setDate(e.target.value)} className={`${inputClass} !w-40`} />
                    <button type="button" aria-label="Giorno successivo" onClick={() => setDate(addDays(date, 1))} className={`${secondaryButton} !px-2`}><ChevronRight className="h-4 w-4" /></button>
                    <button type="button" onClick={() => setDate(todayInZone(tz))} className={secondaryButton}>Oggi</button>
                </div>
                <div className="flex items-center gap-4">
                    <label className="flex items-center gap-1.5 text-xs text-slate-600">
                        <input type="checkbox" checked={showCancelled} onChange={(e) => setShowCancelled(e.target.checked)} className="h-3.5 w-3.5 accent-violet-600" />
                        Mostra annullati
                    </label>
                    <button type="button" onClick={() => setCreating({ operatorId: columns[0]?.id, time: '09:00' })} disabled={columns.length === 0} className={primaryButton}>
                        <Plus className="h-4 w-4" /> Nuovo appuntamento
                    </button>
                </div>
            </div>

            <p className="mb-3 text-sm capitalize text-slate-600">
                {formatDate(zonedToUtcIso(date, '12:00', tz), tz)} · {blocks.filter((b) => b.appointment.status !== AppointmentStatus.Cancelled).length} servizi in agenda
            </p>

            {dayHours.length === 0 && hours.length > 0 && (
                <p className="mb-3 rounded-lg border border-amber-200 bg-amber-50 p-2 text-xs text-amber-800">Il salone risulta chiuso in questo giorno della settimana: i clienti non possono prenotare.</p>
            )}

            {columns.length === 0 ? (
                <p className="rounded-lg border border-slate-200 bg-slate-50 p-4 text-sm text-slate-600">
                    Nessun operatore attivo. Aggiungi gli operatori e i loro turni nella sezione «Operatori» per usare l&apos;agenda.
                </p>
            ) : (
                <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                    <div className="flex min-w-max">
                        <div className="sticky left-0 z-10 w-14 shrink-0 border-r border-slate-200 bg-white">
                            <div className="h-9 border-b border-slate-200" />
                            <div className="relative" style={{ height }}>
                                {hourMarks.map((m) => (
                                    <span key={m} className="absolute right-2 -translate-y-1/2 text-[11px] text-slate-400" style={{ top: (m - startMin) * PX_PER_MIN }}>
                                        {minutesToTime(m)}
                                    </span>
                                ))}
                            </div>
                        </div>

                        {columns.map((col) => (
                            <div key={col.id} className="w-52 shrink-0 border-r border-slate-100 last:border-r-0">
                                <div className="flex h-9 items-center justify-center border-b border-slate-200 bg-slate-50 px-2 text-xs font-semibold text-slate-700">{col.name}</div>
                                <div className="relative cursor-pointer" style={{ height }} onClick={(e) => onColumnClick(e, col.id)}>
                                    {hourMarks.map((m) => (
                                        <div key={m} className="pointer-events-none absolute inset-x-0 border-t border-slate-100" style={{ top: (m - startMin) * PX_PER_MIN }} />
                                    ))}
                                    {date === now.today && now.minutes >= startMin && now.minutes <= endMin && (
                                        <div className="pointer-events-none absolute inset-x-0 z-10 border-t-2 border-red-400" style={{ top: (now.minutes - startMin) * PX_PER_MIN }} />
                                    )}
                                    {blocks
                                        .filter((b) => b.item.operatorId === col.id)
                                        .map((b) => (
                                            <button
                                                key={b.item.id}
                                                type="button"
                                                onClick={(e) => { e.stopPropagation(); setSelected(b.appointment); }}
                                                className={`absolute inset-x-1 overflow-hidden rounded-md border px-2 py-1 text-left text-[11px] leading-tight shadow-sm hover:brightness-95 ${STATUS_STYLE[b.appointment.status]?.block ?? ''}`}
                                                style={{ top: (b.startMin - startMin) * PX_PER_MIN, height: Math.max(22, (b.endMin - b.startMin) * PX_PER_MIN - 2) }}
                                                title={`${b.appointment.customerName} – ${b.item.serviceName}`}
                                            >
                                                <span className="block truncate font-semibold">{b.appointment.customerName}</span>
                                                <span className="block truncate">{formatTime(b.item.startUtc, tz)} {b.item.serviceName}</span>
                                            </button>
                                        ))}
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            )}
            {isLoading && <p className="mt-2 text-xs text-slate-400">Caricamento agenda...</p>}

            {selected && <AppointmentModal key={selected.id} appointment={selected} tz={tz} salonId={salonId} onClose={() => setSelected(null)} />}
            {creating && (
                <NewAppointmentModal
                    key={`${creating.operatorId}-${creating.time}`}
                    salonId={salonId}
                    tz={tz}
                    operators={operators.filter((o) => o.isActive)}
                    initial={{ operatorId: creating.operatorId, date, time: creating.time }}
                    onClose={() => setCreating(null)}
                />
            )}
        </div>
    );
}
