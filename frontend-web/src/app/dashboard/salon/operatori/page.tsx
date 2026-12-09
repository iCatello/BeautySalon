'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus, Trash2 } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { ABSENCE_REASONS, AbsenceRow, OPERATOR_ROLES, Operator, ScheduleRow } from '@/types/api';
import { Field, Modal, Notice, dangerButton, inputClass, primaryButton } from '@/components/ui';
import WeekEditor, { DayRow, validateWeek, weekFromApi, weekToApi } from '@/components/salon/WeekEditor';
import { useSalon } from '@/components/salon/SalonContext';
import { addDays, localDate, zonedToUtcIso } from '@/lib/zoned-time';

function DataTab({ salonId, op, onSaved }: { salonId: string; op?: Operator; onSaved: (o: Operator) => void }) {
    const qc = useQueryClient();
    const [f, setF] = useState({
        firstName: op?.firstName ?? '',
        lastName: op?.lastName ?? '',
        email: op?.email ?? '',
        phone: op?.phoneNumber ?? '',
        role: Math.max(0, OPERATOR_ROLES.indexOf((op?.role ?? 'Staff') as (typeof OPERATOR_ROLES)[number])),
        isActive: op?.isActive ?? true,
    });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: async (): Promise<Operator> => {
            if (op) {
                await apiClient.put(`/operators/${op.id}`, {
                    firstName: f.firstName.trim(), lastName: f.lastName.trim(), phoneNumber: f.phone.trim() || null, role: f.role, isActive: f.isActive,
                });
                return { ...op, firstName: f.firstName.trim(), lastName: f.lastName.trim(), phoneNumber: f.phone.trim() || undefined, role: OPERATOR_ROLES[f.role], isActive: f.isActive };
            }
            return (await apiClient.post('/operators', {
                salonId, firstName: f.firstName.trim(), lastName: f.lastName.trim(), email: f.email.trim(), phoneNumber: f.phone.trim() || null, role: f.role,
            })).data as Operator;
        },
        onSuccess: (saved) => {
            setMessage({ kind: 'ok', text: op ? 'Operatore salvato.' : 'Operatore creato: imposta ora i turni. Potrà accedere con l\'account Google di questa email.' });
            qc.invalidateQueries({ queryKey: ['operators', salonId] });
            qc.invalidateQueries({ queryKey: ['availability'] });
            onSaved(saved);
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const valid = f.firstName.trim() && f.lastName.trim() && (op || /^\S+@\S+\.\S+$/.test(f.email.trim()));

    return (
        <div className="grid gap-4 sm:grid-cols-2">
            <Field label="Nome"><input value={f.firstName} onChange={(e) => setF({ ...f, firstName: e.target.value })} className={inputClass} /></Field>
            <Field label="Cognome"><input value={f.lastName} onChange={(e) => setF({ ...f, lastName: e.target.value })} className={inputClass} /></Field>
            <Field label="Email" hint={op ? 'Non modificabile.' : 'Serve per l\'accesso con Google.'}>
                <input type="email" value={f.email} disabled={!!op} onChange={(e) => setF({ ...f, email: e.target.value })} className={inputClass} />
            </Field>
            <Field label="Telefono"><input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} className={inputClass} /></Field>
            <Field label="Ruolo">
                <select value={f.role} onChange={(e) => setF({ ...f, role: Number(e.target.value) })} className={inputClass}>
                    {OPERATOR_ROLES.map((r, i) => <option key={r} value={i}>{r}</option>)}
                </select>
            </Field>
            {op && (
                <label className="flex items-end gap-2 pb-2 text-sm text-slate-700">
                    <input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} className="h-4 w-4 accent-violet-600" />
                    Attivo (riceve prenotazioni)
                </label>
            )}
            <div className="flex items-center gap-3 sm:col-span-2">
                <button type="button" disabled={!valid || save.isPending} onClick={() => { setMessage(null); save.mutate(); }} className={primaryButton}>
                    {save.isPending ? 'Salvataggio...' : op ? 'Salva' : 'Crea operatore'}
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </div>
    );
}

function ScheduleForm({ operatorId, rows }: { operatorId: string; rows: ScheduleRow[] }) {
    const qc = useQueryClient();
    const [week, setWeek] = useState<DayRow[]>(() =>
        weekFromApi(rows.map((r) => ({ dayOfWeek: r.dayOfWeek, a: r.startTime, b: r.endTime, c: r.breakStartTime, d: r.breakEndTime })))
    );
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: async () =>
            apiClient.put(`/operators/${operatorId}/schedules`, {
                schedules: weekToApi(week).map((r) => ({ dayOfWeek: r.dayOfWeek, startTime: r.a, endTime: r.b, breakStartTime: r.c, breakEndTime: r.d })),
            }),
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Turni salvati.' });
            qc.invalidateQueries({ queryKey: ['schedules', operatorId] });
            qc.invalidateQueries({ queryKey: ['availability'] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const onSave = () => {
        const problem = validateWeek(week);
        if (problem) return setMessage({ kind: 'error', text: problem });
        setMessage(null);
        save.mutate();
    };

    return (
        <div>
            <p className="mb-3 text-xs text-slate-500">Orario di lavoro settimanale. Ai clienti vengono proposti solo gli orari in cui l&apos;operatore è in turno <em>e</em> il salone è aperto.</p>
            <WeekEditor week={week} onChange={setWeek} closedLabel="Non lavora" />
            <div className="mt-3 flex items-center gap-3">
                <button type="button" onClick={onSave} disabled={save.isPending} className={primaryButton}>{save.isPending ? 'Salvataggio...' : 'Salva turni'}</button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </div>
    );
}

function ScheduleTab({ operatorId }: { operatorId: string }) {
    const { data, isSuccess } = useQuery<ScheduleRow[]>({
        queryKey: ['schedules', operatorId],
        queryFn: async () => (await apiClient.get(`/operators/${operatorId}/schedules`)).data,
    });
    if (!isSuccess) return <p className="text-sm text-slate-400">Caricamento...</p>;
    return <ScheduleForm operatorId={operatorId} rows={data} />;
}

function AbsencesTab({ operatorId, tz }: { operatorId: string; tz: string }) {
    const qc = useQueryClient();
    const { data: absences = [] } = useQuery<AbsenceRow[]>({
        queryKey: ['absences', operatorId],
        queryFn: async () => (await apiClient.get(`/operators/${operatorId}/absences`)).data,
    });
    const [form, setForm] = useState({ from: '', to: '', reason: 0, notes: '' });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const refresh = () => {
        qc.invalidateQueries({ queryKey: ['absences', operatorId] });
        qc.invalidateQueries({ queryKey: ['availability'] });
    };

    const add = useMutation({
        mutationFn: async () =>
            apiClient.post(`/operators/${operatorId}/absences`, {
                startUtc: zonedToUtcIso(form.from, '00:00', tz),
                // giornata intera: fino alla mezzanotte del giorno successivo all'ultimo giorno di assenza
                endUtc: zonedToUtcIso(addDays(form.to || form.from, 1), '00:00', tz),
                reason: form.reason,
                notes: form.notes.trim() || null,
            }),
        onSuccess: () => {
            setForm({ from: '', to: '', reason: 0, notes: '' });
            setMessage({ kind: 'ok', text: 'Assenza aggiunta. Gli appuntamenti già presenti non vengono annullati: controllali in agenda.' });
            refresh();
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const remove = useMutation({
        mutationFn: async (id: string) => apiClient.delete(`/operators/${operatorId}/absences/${id}`),
        onSuccess: refresh,
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const fmt = (iso: string) => new Intl.DateTimeFormat('it-IT', { day: 'numeric', month: 'short', year: 'numeric', timeZone: tz }).format(new Date(iso));
    const lastDay = (endIso: string) => new Date(new Date(endIso).getTime() - 60_000).toISOString();

    return (
        <div>
            <div className="mb-4 grid gap-3 sm:grid-cols-5">
                <Field label="Dal"><input type="date" value={form.from} onChange={(e) => setForm({ ...form, from: e.target.value })} className={inputClass} /></Field>
                <Field label="Al (facoltativo)"><input type="date" min={form.from} value={form.to} onChange={(e) => setForm({ ...form, to: e.target.value })} className={inputClass} /></Field>
                <Field label="Motivo">
                    <select value={form.reason} onChange={(e) => setForm({ ...form, reason: Number(e.target.value) })} className={inputClass}>
                        {ABSENCE_REASONS.map((r, i) => <option key={r} value={i}>{r}</option>)}
                    </select>
                </Field>
                <Field label="Note"><input value={form.notes} onChange={(e) => setForm({ ...form, notes: e.target.value })} className={inputClass} /></Field>
                <div className="flex items-end">
                    <button type="button" disabled={!form.from || (!!form.to && form.to < form.from) || add.isPending} onClick={() => { setMessage(null); add.mutate(); }} className={primaryButton}>Aggiungi</button>
                </div>
            </div>
            {message && <div className="mb-3"><Notice kind={message.kind}>{message.text}</Notice></div>}
            {absences.length === 0 ? (
                <p className="text-sm text-slate-500">Nessuna assenza registrata.</p>
            ) : (
                <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200">
                    {absences.map((a) => (
                        <li key={a.id} className="flex items-center justify-between gap-3 px-3 py-2 text-sm">
                            <span>
                                <span className="font-medium">{localDate(a.startUtc, tz) === localDate(lastDay(a.endUtc), tz) ? fmt(a.startUtc) : `${fmt(a.startUtc)} – ${fmt(lastDay(a.endUtc))}`}</span>
                                <span className="ml-2 text-slate-500">{ABSENCE_REASONS[a.reason] ?? ''}{a.notes ? ` · ${a.notes}` : ''}</span>
                            </span>
                            <button type="button" aria-label="Elimina assenza" onClick={() => window.confirm('Eliminare questa assenza?') && remove.mutate(a.id)} className={`${dangerButton} !px-2 !py-1`}><Trash2 className="h-4 w-4" /></button>
                        </li>
                    ))}
                </ul>
            )}
        </div>
    );
}

function OperatorModal({ salonId, tz, op, onClose }: { salonId: string; tz: string; op?: Operator; onClose: () => void }) {
    const [current, setCurrent] = useState<Operator | undefined>(op);
    const [tab, setTab] = useState<'dati' | 'turni' | 'assenze'>('dati');
    const tabs = [['dati', 'Dati'], ['turni', 'Turni'], ['assenze', 'Assenze']] as const;

    return (
        <Modal title={current ? `${current.firstName} ${current.lastName}` : 'Nuovo operatore'} onClose={onClose} wide>
            <div className="mb-4 flex gap-1 border-b border-slate-200">
                {tabs.map(([key, label]) => (
                    <button
                        key={key}
                        type="button"
                        disabled={key !== 'dati' && !current}
                        onClick={() => setTab(key)}
                        className={`border-b-2 px-3 py-1.5 text-sm font-medium disabled:opacity-40 ${tab === key ? 'border-violet-600 text-violet-700' : 'border-transparent text-slate-500'}`}
                    >
                        {label}
                    </button>
                ))}
            </div>
            {tab === 'dati' && <DataTab salonId={salonId} op={current} onSaved={setCurrent} />}
            {tab === 'turni' && current && <ScheduleTab operatorId={current.id} />}
            {tab === 'assenze' && current && <AbsencesTab operatorId={current.id} tz={tz} />}
        </Modal>
    );
}

export default function OperatorsPage() {
    const { salonId, tz } = useSalon();
    const [editing, setEditing] = useState<Operator | 'new' | null>(null);

    const { data: operators = [], isLoading } = useQuery<Operator[]>({
        queryKey: ['operators', salonId],
        queryFn: async () => (await apiClient.get(`/operators?salonId=${salonId}`)).data,
        enabled: !!salonId,
    });

    return (
        <div>
            <div className="mb-4 flex items-center justify-between">
                <p className="text-sm text-slate-500">Staff del salone, turni settimanali e assenze.</p>
                <button type="button" onClick={() => setEditing('new')} className={primaryButton}><Plus className="h-4 w-4" /> Nuovo operatore</button>
            </div>

            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {!isLoading && operators.length === 0 && <Notice kind="info">Nessun operatore. Creane uno e imposta i suoi turni per rendere prenotabili i servizi.</Notice>}

            {operators.length > 0 && (
                <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                    <table className="w-full text-left text-sm">
                        <thead className="bg-slate-50 text-xs text-slate-500">
                            <tr><th className="px-4 py-2 font-medium">Nome</th><th className="px-4 py-2 font-medium">Email</th><th className="px-4 py-2 font-medium">Ruolo</th><th className="px-4 py-2 font-medium">Stato</th><th className="px-4 py-2" /></tr>
                        </thead>
                        <tbody className="divide-y divide-slate-100">
                            {operators.map((o) => (
                                <tr key={o.id} className={o.isActive ? '' : 'text-slate-400'}>
                                    <td className="px-4 py-2.5 font-medium">{o.firstName} {o.lastName}</td>
                                    <td className="px-4 py-2.5">{o.email}</td>
                                    <td className="px-4 py-2.5">{o.role}</td>
                                    <td className="px-4 py-2.5">{o.isActive ? <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] text-emerald-700">Attivo</span> : <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[11px]">Non attivo</span>}</td>
                                    <td className="px-4 py-2.5 text-right"><button type="button" aria-label={`Modifica ${o.firstName}`} onClick={() => setEditing(o)} className="rounded p-1.5 text-slate-500 hover:bg-slate-100"><Pencil className="h-4 w-4" /></button></td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}

            {editing && <OperatorModal key={editing === 'new' ? 'new' : editing.id} salonId={salonId} tz={tz} op={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
        </div>
    );
}
