'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage, formatDate, formatTime } from '@/lib/format';
import { Appointment, AppointmentStatus, Operator, Service, StaffCustomer } from '@/types/api';
import { Field, Modal, Notice, dangerButton, inputClass, primaryButton, secondaryButton } from '@/components/ui';
import { localDate, localMinutes, minutesToTime, zonedToUtcIso } from '@/lib/zoned-time';

export const STATUS_STYLE: Record<number, { label: string; block: string }> = {
    [AppointmentStatus.Draft]: { label: 'Bozza', block: 'border-slate-300 bg-slate-100 text-slate-700' },
    [AppointmentStatus.Confirmed]: { label: 'Confermata', block: 'border-violet-300 bg-violet-100 text-violet-900' },
    [AppointmentStatus.Completed]: { label: 'Completata', block: 'border-emerald-300 bg-emerald-100 text-emerald-900' },
    [AppointmentStatus.Cancelled]: { label: 'Annullata', block: 'border-slate-200 bg-slate-50 text-slate-400 line-through' },
    [AppointmentStatus.NoShow]: { label: 'Non presentato', block: 'border-amber-300 bg-amber-100 text-amber-900' },
};

export function AppointmentModal({ appointment, tz, salonId, onClose }: { appointment: Appointment; tz: string; salonId: string; onClose: () => void }) {
    const qc = useQueryClient();
    const items = [...appointment.items].sort((a, b) => a.startUtc.localeCompare(b.startUtc));
    const first = items[0];
    const last = items[items.length - 1];

    const [reason, setReason] = useState('');
    const [moving, setMoving] = useState(false);
    const [newDate, setNewDate] = useState(localDate(first.startUtc, tz));
    const [newTime, setNewTime] = useState(minutesToTime(localMinutes(first.startUtc, tz)));
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const isActive = appointment.status === AppointmentStatus.Confirmed || appointment.status === AppointmentStatus.Draft;
    const canReinstate = appointment.status === AppointmentStatus.Cancelled || appointment.status === AppointmentStatus.NoShow;

    const done = () => {
        qc.invalidateQueries({ queryKey: ['agenda', salonId] });
        qc.invalidateQueries({ queryKey: ['availability'] });
        onClose();
    };

    const setStatus = useMutation({
        mutationFn: async (status: number) => apiClient.patch(`/appointments/${appointment.id}/status`, { status, reason: status === AppointmentStatus.Cancelled ? reason.trim() || 'Annullata dal salone' : undefined }),
        onSuccess: done,
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const reschedule = useMutation({
        mutationFn: async () => apiClient.post(`/appointments/${appointment.id}/reschedule`, { startUtc: zonedToUtcIso(newDate, newTime, tz) }),
        onSuccess: done,
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const busy = setStatus.isPending || reschedule.isPending;

    return (
        <Modal title="Appuntamento" onClose={onClose}>
            <div className="space-y-1">
                <p className="text-sm font-semibold text-slate-900">{appointment.customerName}</p>
                {appointment.customerPhone && <p className="text-xs text-slate-500">{appointment.customerPhone}</p>}
                <p className="text-sm capitalize text-slate-700">{formatDate(first.startUtc, tz)}, {formatTime(first.startUtc, tz)}–{formatTime(last.endUtc, tz)}</p>
                <span className={`inline-block rounded-full border px-2 py-0.5 text-[11px] ${STATUS_STYLE[appointment.status]?.block ?? ''}`}>{STATUS_STYLE[appointment.status]?.label}</span>
            </div>

            <ul className="my-4 divide-y divide-slate-100 rounded-lg border border-slate-200 text-sm">
                {items.map((i) => (
                    <li key={i.id} className="flex items-center justify-between px-3 py-2">
                        <span>{i.serviceName} <span className="text-xs text-slate-400">· {i.operatorName} · {formatTime(i.startUtc, tz)}</span></span>
                        <span>{i.appliedPrice.toFixed(2)} €</span>
                    </li>
                ))}
                <li className="flex justify-between bg-slate-50 px-3 py-2 font-semibold"><span>Totale</span><span>{appointment.totalPrice.toFixed(2)} €</span></li>
            </ul>
            {appointment.cancellationReason && <p className="mb-3 text-xs text-slate-500">Motivo annullamento: {appointment.cancellationReason}</p>}

            {message && <div className="mb-3"><Notice kind={message.kind}>{message.text}</Notice></div>}

            {isActive && !moving && (
                <div className="space-y-3">
                    <div className="flex flex-wrap gap-2">
                        <button type="button" disabled={busy} onClick={() => setStatus.mutate(AppointmentStatus.Completed)} className={primaryButton}>Completato</button>
                        <button type="button" disabled={busy} onClick={() => setStatus.mutate(AppointmentStatus.NoShow)} className={secondaryButton}>Non presentato</button>
                        <button type="button" disabled={busy} onClick={() => { setMessage(null); setMoving(true); }} className={secondaryButton}>Sposta</button>
                    </div>
                    <div className="flex gap-2">
                        <input aria-label="Motivo annullamento" placeholder="Motivo annullamento (facoltativo)" value={reason} onChange={(e) => setReason(e.target.value)} className={inputClass} />
                        <button type="button" disabled={busy} onClick={() => window.confirm('Annullare questo appuntamento?') && setStatus.mutate(AppointmentStatus.Cancelled)} className={dangerButton}>Annulla</button>
                    </div>
                </div>
            )}

            {isActive && moving && (
                <div className="space-y-3 rounded-lg border border-slate-200 p-3">
                    <p className="text-xs text-slate-500">Servizi e operatori restano invariati. Il nuovo orario non deve sovrapporsi ad altri appuntamenti.</p>
                    <div className="grid grid-cols-2 gap-3">
                        <Field label="Nuova data"><input type="date" value={newDate} onChange={(e) => setNewDate(e.target.value)} className={inputClass} /></Field>
                        <Field label="Nuova ora"><input type="time" step={300} value={newTime} onChange={(e) => setNewTime(e.target.value)} className={inputClass} /></Field>
                    </div>
                    <div className="flex gap-2">
                        <button type="button" disabled={busy || !newDate || !newTime} onClick={() => { setMessage(null); reschedule.mutate(); }} className={primaryButton}>Conferma spostamento</button>
                        <button type="button" disabled={busy} onClick={() => setMoving(false)} className={secondaryButton}>Indietro</button>
                    </div>
                </div>
            )}

            {canReinstate && (
                <button type="button" disabled={busy} onClick={() => setStatus.mutate(AppointmentStatus.Confirmed)} className={secondaryButton}>Ripristina appuntamento</button>
            )}
        </Modal>
    );
}

export function NewAppointmentModal({
    salonId, tz, operators, initial, onClose,
}: {
    salonId: string; tz: string; operators: Operator[];
    initial: { operatorId?: string; date: string; time: string }; onClose: () => void;
}) {
    const qc = useQueryClient();
    const { data: customers = [] } = useQuery<StaffCustomer[]>({
        queryKey: ['customers', salonId],
        queryFn: async () => (await apiClient.get(`/customers?salonId=${salonId}`)).data,
    });
    const { data: services = [] } = useQuery<Service[]>({
        queryKey: ['services-admin', salonId],
        queryFn: async () => (await apiClient.get(`/services?salonId=${salonId}`)).data,
    });

    const [customerId, setCustomerId] = useState('');
    const [search, setSearch] = useState('');
    const [isNew, setIsNew] = useState(false);
    const [nc, setNc] = useState({ firstName: '', lastName: '', phone: '' });
    const [selected, setSelected] = useState<string[]>([]);
    const [operatorId, setOperatorId] = useState(initial.operatorId ?? operators[0]?.id ?? '');
    const [date, setDate] = useState(initial.date);
    const [time, setTime] = useState(initial.time);
    const [deposit, setDeposit] = useState('');
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const activeServices = services.filter((s) => s.isActive !== false);
    const q = search.trim().toLowerCase();
    const shown = (q ? customers.filter((c) => `${c.firstName} ${c.lastName} ${c.phoneNumber ?? ''}`.toLowerCase().includes(q)) : customers).slice(0, 50);
    const chosen = selected.map((id) => activeServices.find((s) => s.id === id)).filter((s): s is Service => !!s);
    const minutes = chosen.reduce((m, s) => m + s.defaultDurationMinutes, 0);
    const total = chosen.reduce((m, s) => m + s.defaultPrice, 0);

    const create = useMutation({
        mutationFn: async () => {
            let cid = customerId;
            if (isNew) {
                const res = await apiClient.post('/customers', { salonId, firstName: nc.firstName.trim(), lastName: nc.lastName.trim(), phoneNumber: nc.phone.trim() || null });
                cid = res.data.id;
            }
            return apiClient.post('/appointments', {
                salonId,
                customerId: cid,
                startUtc: zonedToUtcIso(date, time, tz),
                depositAmount: deposit ? Number(deposit) : 0,
                items: selected.map((serviceId) => ({ serviceId, operatorId })),
            });
        },
        onSuccess: () => {
            qc.invalidateQueries({ queryKey: ['agenda', salonId] });
            qc.invalidateQueries({ queryKey: ['customers', salonId] });
            qc.invalidateQueries({ queryKey: ['availability'] });
            onClose();
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e, 'Impossibile creare l\'appuntamento.') }),
    });

    const customerOk = isNew ? nc.firstName.trim() && nc.lastName.trim() : !!customerId;
    const canSave = customerOk && selected.length > 0 && !!operatorId && !!date && !!time;
    const toggle = (id: string) => setSelected(selected.includes(id) ? selected.filter((x) => x !== id) : [...selected, id]);

    return (
        <Modal title="Nuovo appuntamento" onClose={onClose} wide>
            <div className="grid gap-5 md:grid-cols-2">
                <div>
                    <div className="mb-2 flex items-center justify-between">
                        <h3 className="text-sm font-semibold text-slate-900">Cliente</h3>
                        <button type="button" onClick={() => { setIsNew(!isNew); setCustomerId(''); }} className="text-xs font-medium text-violet-700 hover:underline">{isNew ? 'Scegli esistente' : '+ Nuovo cliente'}</button>
                    </div>
                    {isNew ? (
                        <div className="space-y-3">
                            <Field label="Nome"><input value={nc.firstName} onChange={(e) => setNc({ ...nc, firstName: e.target.value })} className={inputClass} /></Field>
                            <Field label="Cognome"><input value={nc.lastName} onChange={(e) => setNc({ ...nc, lastName: e.target.value })} className={inputClass} /></Field>
                            <Field label="Telefono"><input value={nc.phone} onChange={(e) => setNc({ ...nc, phone: e.target.value })} className={inputClass} /></Field>
                        </div>
                    ) : (
                        <>
                            <input aria-label="Cerca cliente" placeholder="Cerca per nome o telefono" value={search} onChange={(e) => setSearch(e.target.value)} className={`${inputClass} mb-2`} />
                            <ul className="max-h-48 divide-y divide-slate-100 overflow-y-auto rounded-lg border border-slate-200 text-sm">
                                {shown.length === 0 && <li className="px-3 py-2 text-slate-400">Nessun cliente trovato</li>}
                                {shown.map((c) => (
                                    <li key={c.id}>
                                        <button type="button" onClick={() => setCustomerId(c.id)} className={`flex w-full items-center justify-between px-3 py-2 text-left hover:bg-slate-50 ${customerId === c.id ? 'bg-violet-50 font-medium' : ''}`}>
                                            <span>{c.lastName} {c.firstName}</span><span className="text-xs text-slate-400">{c.phoneNumber}</span>
                                        </button>
                                    </li>
                                ))}
                            </ul>
                        </>
                    )}
                </div>

                <div>
                    <h3 className="mb-2 text-sm font-semibold text-slate-900">Servizi</h3>
                    <ul className="max-h-48 divide-y divide-slate-100 overflow-y-auto rounded-lg border border-slate-200 text-sm">
                        {activeServices.length === 0 && <li className="px-3 py-2 text-slate-400">Nessun servizio attivo</li>}
                        {activeServices.map((s) => (
                            <li key={s.id}>
                                <label className="flex cursor-pointer items-center justify-between gap-2 px-3 py-2 hover:bg-slate-50">
                                    <span className="flex items-center gap-2"><input type="checkbox" checked={selected.includes(s.id)} onChange={() => toggle(s.id)} className="h-4 w-4 accent-violet-600" />{s.name}</span>
                                    <span className="text-xs text-slate-400">{s.defaultDurationMinutes}′ · {s.defaultPrice.toFixed(2)} €</span>
                                </label>
                            </li>
                        ))}
                    </ul>
                    {chosen.length > 0 && <p className="mt-1 text-xs text-slate-500">Indicativamente {minutes} min · {total.toFixed(2)} € (durata e prezzo possono variare per operatore)</p>}
                </div>

                <div className="grid grid-cols-2 gap-3 md:col-span-2 md:grid-cols-4">
                    <Field label="Operatore">
                        <select value={operatorId} onChange={(e) => setOperatorId(e.target.value)} className={inputClass}>
                            {operators.map((o) => <option key={o.id} value={o.id}>{o.firstName} {o.lastName}</option>)}
                        </select>
                    </Field>
                    <Field label="Data"><input type="date" value={date} onChange={(e) => setDate(e.target.value)} className={inputClass} /></Field>
                    <Field label="Ora"><input type="time" step={300} value={time} onChange={(e) => setTime(e.target.value)} className={inputClass} /></Field>
                    <Field label="Caparra (€)"><input type="number" min={0} step="0.5" value={deposit} onChange={(e) => setDeposit(e.target.value)} className={inputClass} /></Field>
                </div>
            </div>

            <p className="mt-3 text-xs text-slate-400">Come staff puoi prenotare anche fuori dagli orari proposti ai clienti (telefono, walk-in), ma non sovrapporti ad altri appuntamenti dello stesso operatore.</p>

            <div className="mt-4 flex items-center gap-3">
                <button type="button" disabled={!canSave || create.isPending} onClick={() => { setMessage(null); create.mutate(); }} className={primaryButton}>
                    {create.isPending ? 'Creazione...' : 'Crea appuntamento'}
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </Modal>
    );
}
