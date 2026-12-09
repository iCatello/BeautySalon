'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { Operator, OperatorServiceLink, Service } from '@/types/api';
import { Field, Modal, Notice, dangerButton, inputClass, primaryButton, secondaryButton } from '@/components/ui';
import { useSalon } from '@/components/salon/SalonContext';

interface FormState {
    name: string;
    description: string;
    price: string;
    duration: string;
    posa: string;
    buffer: string;
    category: string;
    sortOrder: string;
    isActive: boolean;
}

const toForm = (s?: Service): FormState => ({
    name: s?.name ?? '',
    description: s?.description ?? '',
    price: s ? String(s.defaultPrice) : '',
    duration: s ? String(s.defaultDurationMinutes) : '30',
    posa: String(s?.processingTimeMinutes ?? 0),
    buffer: String(s?.bufferTimeMinutes ?? 0),
    category: s?.category ?? '',
    sortOrder: String(s?.sortOrder ?? 0),
    isActive: s?.isActive ?? true,
});

interface AssignState {
    [operatorId: string]: { enabled: boolean; duration: string; price: string };
}

function AssignmentsForm({ serviceId, operators, links }: { serviceId: string; operators: Operator[]; links: OperatorServiceLink[] }) {
    const qc = useQueryClient();
    const [state, setState] = useState<AssignState>(() =>
        Object.fromEntries(
            operators.map((o) => {
                const l = links.find((x) => x.operatorId === o.id);
                return [o.id, { enabled: !!l, duration: l?.hasCustomOverride ? String(l.effectiveDurationMinutes) : '', price: l?.hasCustomOverride ? String(l.effectivePrice) : '' }];
            })
        )
    );
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: async () => {
            for (const o of operators) {
                const s = state[o.id];
                const wasEnabled = links.some((l) => l.operatorId === o.id);
                if (s.enabled) {
                    await apiClient.post(`/services/${serviceId}/operators`, {
                        operatorId: o.id,
                        customDurationMinutes: s.duration ? Number(s.duration) : null,
                        customPrice: s.price ? Number(s.price) : null,
                    });
                } else if (wasEnabled) {
                    await apiClient.delete(`/services/${serviceId}/operators/${o.id}`);
                }
            }
        },
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Abilitazioni salvate.' });
            qc.invalidateQueries({ queryKey: ['service-operators', serviceId] });
            qc.invalidateQueries({ queryKey: ['availability'] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const patch = (id: string, p: Partial<AssignState[string]>) => setState({ ...state, [id]: { ...state[id], ...p } });

    return (
        <div className="mt-6 border-t border-slate-200 pt-4">
            <h3 className="text-sm font-semibold text-slate-900">Operatori che eseguono il servizio</h3>
            <p className="mb-3 text-xs text-slate-500">Solo gli operatori abilitati vengono proposti ai clienti. Durata e prezzo personalizzati sono facoltativi.</p>
            {operators.length === 0 ? (
                <p className="text-sm text-slate-500">Nessun operatore attivo: creane uno nella sezione Operatori.</p>
            ) : (
                <ul className="space-y-2">
                    {operators.map((o) => (
                        <li key={o.id} className="flex flex-wrap items-center gap-3 rounded-lg border border-slate-200 px-3 py-2">
                            <label className="flex min-w-[10rem] flex-1 items-center gap-2 text-sm text-slate-800">
                                <input type="checkbox" checked={state[o.id].enabled} onChange={(e) => patch(o.id, { enabled: e.target.checked })} className="h-4 w-4 accent-violet-600" />
                                {o.firstName} {o.lastName}
                            </label>
                            {state[o.id].enabled && (
                                <>
                                    <input aria-label={`Durata personalizzata ${o.firstName}`} type="number" min={1} placeholder="Durata (min)" value={state[o.id].duration} onChange={(e) => patch(o.id, { duration: e.target.value })} className={`${inputClass} !w-32`} />
                                    <input aria-label={`Prezzo personalizzato ${o.firstName}`} type="number" min={0} step="0.5" placeholder="Prezzo (€)" value={state[o.id].price} onChange={(e) => patch(o.id, { price: e.target.value })} className={`${inputClass} !w-28`} />
                                </>
                            )}
                        </li>
                    ))}
                </ul>
            )}
            <div className="mt-3 flex items-center gap-3">
                <button type="button" disabled={save.isPending || operators.length === 0} onClick={() => { setMessage(null); save.mutate(); }} className={secondaryButton}>
                    Salva abilitazioni
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </div>
    );
}

function Assignments({ serviceId, operators }: { serviceId: string; operators: Operator[] }) {
    const { data: links, isSuccess } = useQuery<OperatorServiceLink[]>({
        queryKey: ['service-operators', serviceId],
        queryFn: async () => (await apiClient.get(`/services/${serviceId}/operators`)).data,
    });
    if (!isSuccess) return <p className="mt-6 text-sm text-slate-400">Caricamento abilitazioni...</p>;
    return <AssignmentsForm serviceId={serviceId} operators={operators} links={links} />;
}

function ServiceModal({ salonId, service, operators, onClose }: { salonId: string; service?: Service; operators: Operator[]; onClose: () => void }) {
    const qc = useQueryClient();
    const [current, setCurrent] = useState<Service | undefined>(service);
    const [f, setF] = useState<FormState>(() => toForm(service));
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const duration = Number(f.duration);
    const valid = f.name.trim() && Number(f.price) >= 0 && f.price !== '' && duration > 0 && Number(f.posa) >= 0 && Number(f.posa) < duration && Number(f.buffer) >= 0;

    const body = () => ({
        name: f.name.trim(),
        description: f.description.trim() || null,
        defaultPrice: Number(f.price),
        defaultDurationMinutes: duration,
        processingTimeMinutes: Number(f.posa),
        bufferTimeMinutes: Number(f.buffer),
        category: f.category.trim() || null,
        sortOrder: Number(f.sortOrder) || 0,
    });

    const refresh = () => {
        qc.invalidateQueries({ queryKey: ['services-admin', salonId] });
        qc.invalidateQueries({ queryKey: ['availability'] });
    };

    const save = useMutation({
        mutationFn: async () => {
            if (current) {
                await apiClient.put(`/services/${current.id}`, { ...body(), isActive: f.isActive });
                return current;
            }
            return (await apiClient.post('/services', { salonId, ...body() })).data as Service;
        },
        onSuccess: (saved) => {
            const wasNew = !current;
            setCurrent(saved);
            setMessage({ kind: 'ok', text: wasNew ? 'Servizio creato: ora scegli gli operatori che lo eseguono.' : 'Servizio salvato.' });
            refresh();
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const remove = useMutation({
        mutationFn: async () => (await apiClient.delete(`/services/${current!.id}`)).data as { message?: string } | '',
        onSuccess: (data) => {
            refresh();
            if (data && typeof data === 'object' && data.message) window.alert(data.message);
            onClose();
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const set = (key: keyof FormState, label: string, props: React.InputHTMLAttributes<HTMLInputElement> = {}, hint?: string) => (
        <Field label={label} hint={hint}>
            <input value={String(f[key])} onChange={(e) => setF({ ...f, [key]: e.target.value })} className={inputClass} {...props} />
        </Field>
    );

    return (
        <Modal title={current ? 'Modifica servizio' : 'Nuovo servizio'} onClose={onClose} wide>
            <div className="grid gap-4 sm:grid-cols-2">
                <div className="sm:col-span-2">{set('name', 'Nome', { maxLength: 150 })}</div>
                <div className="sm:col-span-2">{set('description', 'Descrizione (facoltativa)')}</div>
                {set('price', 'Prezzo (€)', { type: 'number', min: 0, step: '0.5' })}
                {set('duration', 'Durata totale (minuti)', { type: 'number', min: 1 }, 'Tempo che il cliente passa in salone, posa inclusa.')}
                {set('posa', 'Di cui tempo di posa (minuti)', { type: 'number', min: 0 }, 'Parte finale in cui l\'operatore è libero (es. colore in posa).')}
                {set('buffer', 'Riordino dopo il servizio (minuti)', { type: 'number', min: 0 }, 'Tempo in cui l\'operatore è occupato dopo il cliente.')}
                {set('category', 'Categoria', { placeholder: 'Es. Capelli' })}
                {set('sortOrder', 'Posizione nel listino', { type: 'number' }, 'Numeri più bassi compaiono prima.')}
                {current && (
                    <label className="flex items-center gap-2 text-sm text-slate-700 sm:col-span-2">
                        <input type="checkbox" checked={f.isActive} onChange={(e) => setF({ ...f, isActive: e.target.checked })} className="h-4 w-4 accent-violet-600" />
                        Prenotabile dai clienti
                    </label>
                )}
            </div>

            {Number(f.posa) >= duration && duration > 0 && <div className="mt-3"><Notice kind="error">Il tempo di posa deve essere inferiore alla durata totale.</Notice></div>}

            <div className="mt-4 flex flex-wrap items-center gap-3">
                <button type="button" disabled={!valid || save.isPending} onClick={() => { setMessage(null); save.mutate(); }} className={primaryButton}>
                    {save.isPending ? 'Salvataggio...' : current ? 'Salva modifiche' : 'Crea servizio'}
                </button>
                {current && (
                    <button type="button" disabled={remove.isPending} onClick={() => window.confirm('Eliminare il servizio? Se ha uno storico di prenotazioni verrà solo disattivato.') && remove.mutate()} className={dangerButton}>
                        Elimina
                    </button>
                )}
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>

            {current && <Assignments serviceId={current.id} operators={operators} />}
        </Modal>
    );
}

export default function ServicesPage() {
    const { salonId } = useSalon();
    const [editing, setEditing] = useState<Service | 'new' | null>(null);

    const { data: services = [], isLoading } = useQuery<Service[]>({
        queryKey: ['services-admin', salonId],
        queryFn: async () => (await apiClient.get(`/services?salonId=${salonId}`)).data,
        enabled: !!salonId,
    });
    const { data: operators = [] } = useQuery<Operator[]>({
        queryKey: ['operators', salonId],
        queryFn: async () => (await apiClient.get(`/operators?salonId=${salonId}`)).data,
        enabled: !!salonId,
    });

    const activeOperators = operators.filter((o) => o.isActive);
    const groups = new Map<string, Service[]>();
    for (const s of services) {
        const key = s.category?.trim() || 'Senza categoria';
        groups.set(key, [...(groups.get(key) ?? []), s]);
    }

    return (
        <div>
            <div className="mb-4 flex items-center justify-between">
                <p className="text-sm text-slate-500">Listino del salone: prezzi, durate, tempi di posa e operatori abilitati.</p>
                <button type="button" onClick={() => setEditing('new')} className={primaryButton}><Plus className="h-4 w-4" /> Nuovo servizio</button>
            </div>

            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {!isLoading && services.length === 0 && <Notice kind="info">Nessun servizio ancora. Creane uno per iniziare a ricevere prenotazioni.</Notice>}

            {[...groups.entries()].map(([category, list]) => (
                <section key={category} className="mb-6">
                    <h2 className="mb-2 text-xs font-semibold uppercase tracking-wide text-slate-500">{category}</h2>
                    <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                        <table className="w-full text-left text-sm">
                            <thead className="bg-slate-50 text-xs text-slate-500">
                                <tr>
                                    <th className="px-4 py-2 font-medium">Servizio</th>
                                    <th className="px-4 py-2 font-medium">Durata</th>
                                    <th className="px-4 py-2 font-medium">Prezzo</th>
                                    <th className="px-4 py-2 font-medium">Stato</th>
                                    <th className="px-4 py-2" />
                                </tr>
                            </thead>
                            <tbody className="divide-y divide-slate-100">
                                {list.map((s) => (
                                    <tr key={s.id} className={s.isActive === false ? 'text-slate-400' : ''}>
                                        <td className="px-4 py-2.5 font-medium">{s.name}</td>
                                        <td className="px-4 py-2.5">
                                            {s.defaultDurationMinutes} min
                                            {!!s.processingTimeMinutes && <span className="text-xs text-slate-400"> (posa {s.processingTimeMinutes})</span>}
                                        </td>
                                        <td className="px-4 py-2.5">{s.defaultPrice.toFixed(2)} €</td>
                                        <td className="px-4 py-2.5">
                                            {s.isActive === false ? <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[11px]">Disattivato</span> : <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] text-emerald-700">Attivo</span>}
                                        </td>
                                        <td className="px-4 py-2.5 text-right">
                                            <button type="button" onClick={() => setEditing(s)} aria-label={`Modifica ${s.name}`} className="rounded p-1.5 text-slate-500 hover:bg-slate-100"><Pencil className="h-4 w-4" /></button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                </section>
            ))}

            {editing && (
                <ServiceModal
                    key={editing === 'new' ? 'new' : editing.id}
                    salonId={salonId}
                    service={editing === 'new' ? undefined : editing}
                    operators={activeOperators}
                    onClose={() => setEditing(null)}
                />
            )}
        </div>
    );
}
