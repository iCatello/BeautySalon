'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Trash2 } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { ClosureRow, OpeningHourRow } from '@/types/api';
import { Field, Notice, dangerButton, inputClass, primaryButton } from '@/components/ui';
import WeekEditor, { DayRow, validateWeek, weekFromApi, weekToApi } from '@/components/salon/WeekEditor';
import { useSalon } from '@/components/salon/SalonContext';

function OpeningHours({ salonId, rows }: { salonId: string; rows: OpeningHourRow[] }) {
    const qc = useQueryClient();
    const [week, setWeek] = useState<DayRow[]>(() =>
        weekFromApi(rows.map((r) => ({ dayOfWeek: r.dayOfWeek, a: r.openTime, b: r.closeTime, c: r.breakStartTime, d: r.breakEndTime })))
    );
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: async () =>
            apiClient.put(
                `/salons/${salonId}/opening-hours`,
                weekToApi(week).map((r) => ({ dayOfWeek: r.dayOfWeek, openTime: r.a, closeTime: r.b, breakStartTime: r.c, breakEndTime: r.d }))
            ),
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Orari di apertura salvati.' });
            qc.invalidateQueries({ queryKey: ['opening-hours', salonId] });
            qc.invalidateQueries({ queryKey: ['availability'] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const onSave = () => {
        const problem = validateWeek(week);
        if (problem) return setMessage({ kind: 'error', text: problem });
        if (!week.some((d) => d.open) && !window.confirm('Nessun giorno di apertura: il salone non avrà orari e i clienti vedranno solo i turni degli operatori. Continuare?')) return;
        setMessage(null);
        save.mutate();
    };

    return (
        <section className="mb-10">
            <h2 className="text-base font-semibold text-slate-900">Orari di apertura</h2>
            <p className="mb-3 text-xs text-slate-500">
                I clienti possono prenotare solo quando il salone è aperto <em>e</em> l&apos;operatore è in turno. Un giorno non spuntato = salone chiuso.
            </p>
            <WeekEditor week={week} onChange={setWeek} closedLabel="Chiuso" />
            <div className="mt-3 flex items-center gap-3">
                <button type="button" onClick={onSave} disabled={save.isPending} className={primaryButton}>
                    {save.isPending ? 'Salvataggio...' : 'Salva orari'}
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </section>
    );
}

function Closures({ salonId, tz }: { salonId: string; tz: string }) {
    const qc = useQueryClient();
    const { data: closures = [] } = useQuery<ClosureRow[]>({
        queryKey: ['closures', salonId],
        queryFn: async () => (await apiClient.get(`/salons/${salonId}/closures`)).data,
    });

    const [form, setForm] = useState({ startDate: '', endDate: '', reason: '', recurring: false });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const refresh = () => {
        qc.invalidateQueries({ queryKey: ['closures', salonId] });
        qc.invalidateQueries({ queryKey: ['availability'] });
    };

    const add = useMutation({
        mutationFn: async () =>
            apiClient.post(`/salons/${salonId}/closures`, {
                startDate: form.startDate,
                endDate: form.endDate || form.startDate,
                reason: form.reason || null,
                isRecurringYearly: form.recurring,
            }),
        onSuccess: () => {
            setForm({ startDate: '', endDate: '', reason: '', recurring: false });
            setMessage({ kind: 'ok', text: 'Chiusura aggiunta. Gli appuntamenti già presenti in quei giorni non vengono annullati automaticamente: controllali in agenda.' });
            refresh();
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const remove = useMutation({
        mutationFn: async (id: string) => apiClient.delete(`/salons/${salonId}/closures/${id}`),
        onSuccess: refresh,
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const fmt = (d: string) => new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'short', year: 'numeric', timeZone: 'UTC' }).format(new Date(`${d}T00:00:00Z`));
    const fmtNoYear = (d: string) => new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'long', timeZone: 'UTC' }).format(new Date(`${d}T00:00:00Z`));
    void tz;

    const canAdd = !!form.startDate && (!form.endDate || form.endDate >= form.startDate);

    return (
        <section>
            <h2 className="text-base font-semibold text-slate-900">Giorni di chiusura</h2>
            <p className="mb-3 text-xs text-slate-500">Ferie, festività e chiusure straordinarie. Le chiusure «ogni anno» valgono per la stessa data di tutti gli anni.</p>

            <div className="mb-4 grid gap-3 rounded-lg border border-slate-200 bg-white p-4 sm:grid-cols-5">
                <Field label="Dal">
                    <input type="date" value={form.startDate} onChange={(e) => setForm({ ...form, startDate: e.target.value })} className={inputClass} />
                </Field>
                <Field label="Al (facoltativo)">
                    <input type="date" value={form.endDate} min={form.startDate} onChange={(e) => setForm({ ...form, endDate: e.target.value })} className={inputClass} />
                </Field>
                <div className="sm:col-span-2">
                    <Field label="Motivo">
                        <input type="text" value={form.reason} maxLength={200} placeholder="Es. Ferragosto" onChange={(e) => setForm({ ...form, reason: e.target.value })} className={inputClass} />
                    </Field>
                </div>
                <div className="flex flex-col justify-end gap-2">
                    <label className="flex items-center gap-1.5 text-xs text-slate-600">
                        <input type="checkbox" checked={form.recurring} onChange={(e) => setForm({ ...form, recurring: e.target.checked })} className="h-3.5 w-3.5 accent-violet-600" />
                        Ogni anno
                    </label>
                    <button type="button" disabled={!canAdd || add.isPending} onClick={() => { setMessage(null); add.mutate(); }} className={primaryButton}>
                        Aggiungi
                    </button>
                </div>
            </div>

            {message && <div className="mb-3"><Notice kind={message.kind}>{message.text}</Notice></div>}

            {closures.length === 0 ? (
                <p className="text-sm text-slate-500">Nessuna chiusura impostata.</p>
            ) : (
                <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200 bg-white">
                    {closures.map((c) => (
                        <li key={c.id} className="flex items-center justify-between gap-3 px-4 py-2.5">
                            <div className="text-sm">
                                <span className="font-medium text-slate-900">
                                    {c.isRecurringYearly
                                        ? c.startDate === c.endDate ? fmtNoYear(c.startDate) : `${fmtNoYear(c.startDate)} – ${fmtNoYear(c.endDate)}`
                                        : c.startDate === c.endDate ? fmt(c.startDate) : `${fmt(c.startDate)} – ${fmt(c.endDate)}`}
                                </span>
                                {c.isRecurringYearly && <span className="ml-2 rounded-full bg-violet-50 px-2 py-0.5 text-[11px] text-violet-700">ogni anno</span>}
                                {c.reason && <span className="ml-2 text-slate-500">{c.reason}</span>}
                            </div>
                            <button type="button" aria-label="Elimina chiusura" disabled={remove.isPending} onClick={() => window.confirm('Eliminare questa chiusura?') && remove.mutate(c.id)} className={`${dangerButton} !px-2 !py-1`}>
                                <Trash2 className="h-4 w-4" />
                            </button>
                        </li>
                    ))}
                </ul>
            )}
        </section>
    );
}

export default function HoursPage() {
    const { salonId, tz } = useSalon();
    const { data: rows, isSuccess } = useQuery<OpeningHourRow[]>({
        queryKey: ['opening-hours', salonId],
        queryFn: async () => (await apiClient.get(`/salons/${salonId}/opening-hours`)).data,
        enabled: !!salonId,
    });

    if (!isSuccess) return <p className="text-sm text-slate-400">Caricamento...</p>;

    return (
        <div className="max-w-4xl">
            {/* key: se cambia salone l'editor riparte con i dati del nuovo salone */}
            <OpeningHours key={salonId} salonId={salonId} rows={rows} />
            <Closures salonId={salonId} tz={tz} />
        </div>
    );
}
