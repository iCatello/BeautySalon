'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Pencil, Plus, Search } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage, formatDate, formatTime } from '@/lib/format';
import { Appointment, AppointmentStatus, StaffCustomer } from '@/types/api';
import { Field, Modal, Notice, inputClass, primaryButton } from '@/components/ui';
import { useSalon } from '@/components/salon/SalonContext';

const STATUS_TEXT: Record<number, string> = {
    [AppointmentStatus.Draft]: 'Bozza',
    [AppointmentStatus.Confirmed]: 'Confermata',
    [AppointmentStatus.Completed]: 'Completata',
    [AppointmentStatus.Cancelled]: 'Annullata',
    [AppointmentStatus.NoShow]: 'Non presentato',
};

function History({ salonId, customerId, tz }: { salonId: string; customerId: string; tz: string }) {
    const { data = [], isLoading } = useQuery<Appointment[]>({
        queryKey: ['customer-history', salonId, customerId],
        queryFn: async () => (await apiClient.get(`/appointments?salonId=${salonId}&customerId=${customerId}`)).data,
    });

    return (
        <div className="mt-6 border-t border-slate-200 pt-4">
            <h3 className="mb-2 text-sm font-semibold text-slate-900">Storico appuntamenti</h3>
            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {!isLoading && data.length === 0 && <p className="text-sm text-slate-500">Nessun appuntamento.</p>}
            <ul className="max-h-56 divide-y divide-slate-100 overflow-y-auto rounded-lg border border-slate-200">
                {data.map((a) => {
                    const first = [...a.items].sort((x, y) => x.startUtc.localeCompare(y.startUtc))[0];
                    return (
                        <li key={a.id} className="px-3 py-2 text-sm">
                            <div className="flex items-center justify-between gap-2">
                                <span className="font-medium capitalize">{formatDate(first.startUtc, tz)}, {formatTime(first.startUtc, tz)}</span>
                                <span className="text-xs text-slate-500">{STATUS_TEXT[a.status]}</span>
                            </div>
                            <div className="text-xs text-slate-500">{a.items.map((i) => i.serviceName).join(', ')} · {a.totalPrice.toFixed(2)} €</div>
                        </li>
                    );
                })}
            </ul>
        </div>
    );
}

function CustomerModal({ salonId, tz, customer, onClose }: { salonId: string; tz: string; customer?: StaffCustomer; onClose: () => void }) {
    const qc = useQueryClient();
    const [f, setF] = useState({
        firstName: customer?.firstName ?? '',
        lastName: customer?.lastName ?? '',
        email: customer?.email ?? '',
        phone: customer?.phoneNumber ?? '',
        notes: customer?.notes ?? '',
    });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);
    const locked = !!customer?.hasAccount;

    const save = useMutation({
        mutationFn: async () => {
            const body = { firstName: f.firstName.trim(), lastName: f.lastName.trim(), email: f.email.trim() || null, phoneNumber: f.phone.trim() || null, notes: f.notes.trim() || null };
            if (customer) return apiClient.put(`/customers/${customer.id}?salonId=${salonId}`, body);
            return apiClient.post('/customers', { salonId, ...body });
        },
        onSuccess: (res) => {
            qc.invalidateQueries({ queryKey: ['customers', salonId] });
            if (!customer && res.data?.linkedExisting) {
                setMessage({ kind: 'ok', text: 'Questo cliente era già registrato: è stato collegato al salone senza modificarne i dati.' });
            } else {
                onClose();
            }
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const valid = locked || (f.firstName.trim() && f.lastName.trim());

    return (
        <Modal title={customer ? 'Scheda cliente' : 'Nuovo cliente'} onClose={onClose}>
            {locked && <div className="mb-4"><Notice kind="info">Il cliente ha un account proprio: nome ed email li gestisce lui. Puoi modificare telefono e note del salone.</Notice></div>}
            <div className="grid gap-4 sm:grid-cols-2">
                <Field label="Nome"><input disabled={locked} value={f.firstName} onChange={(e) => setF({ ...f, firstName: e.target.value })} className={inputClass} /></Field>
                <Field label="Cognome"><input disabled={locked} value={f.lastName} onChange={(e) => setF({ ...f, lastName: e.target.value })} className={inputClass} /></Field>
                <Field label="Email (facoltativa)"><input type="email" disabled={locked} value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} className={inputClass} /></Field>
                <Field label="Telefono"><input value={f.phone} onChange={(e) => setF({ ...f, phone: e.target.value })} className={inputClass} /></Field>
                <div className="sm:col-span-2">
                    <Field label="Note del salone" hint="Visibili solo allo staff (allergie, preferenze, ...).">
                        <textarea rows={3} value={f.notes} onChange={(e) => setF({ ...f, notes: e.target.value })} className={inputClass} />
                    </Field>
                </div>
            </div>
            <div className="mt-4 flex items-center gap-3">
                <button type="button" disabled={!valid || save.isPending} onClick={() => { setMessage(null); save.mutate(); }} className={primaryButton}>
                    {save.isPending ? 'Salvataggio...' : customer ? 'Salva' : 'Crea cliente'}
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
            {customer && <History salonId={salonId} customerId={customer.id} tz={tz} />}
        </Modal>
    );
}

export default function CustomersPage() {
    const { salonId, tz } = useSalon();
    const [search, setSearch] = useState('');
    const [editing, setEditing] = useState<StaffCustomer | 'new' | null>(null);

    const { data: customers = [], isLoading } = useQuery<StaffCustomer[]>({
        queryKey: ['customers', salonId],
        queryFn: async () => (await apiClient.get(`/customers?salonId=${salonId}`)).data,
        enabled: !!salonId,
    });

    const q = search.trim().toLowerCase();
    const filtered = q
        ? customers.filter((c) => `${c.firstName} ${c.lastName} ${c.email ?? ''} ${c.phoneNumber ?? ''}`.toLowerCase().includes(q))
        : customers;

    return (
        <div>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
                <div className="relative">
                    <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-slate-400" />
                    <input aria-label="Cerca cliente" placeholder="Cerca per nome, email, telefono" value={search} onChange={(e) => setSearch(e.target.value)} className={`${inputClass} !w-72 pl-9`} />
                </div>
                <button type="button" onClick={() => setEditing('new')} className={primaryButton}><Plus className="h-4 w-4" /> Nuovo cliente</button>
            </div>

            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {!isLoading && customers.length === 0 && <Notice kind="info">Nessun cliente ancora. I clienti compaiono qui quando si registrano con il QR code o li inserisci tu.</Notice>}
            {!isLoading && customers.length > 0 && filtered.length === 0 && <p className="text-sm text-slate-500">Nessun risultato per «{search}».</p>}

            {filtered.length > 0 && (
                <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                    <table className="w-full text-left text-sm">
                        <thead className="bg-slate-50 text-xs text-slate-500">
                            <tr><th className="px-4 py-2 font-medium">Cliente</th><th className="px-4 py-2 font-medium">Contatti</th><th className="px-4 py-2 font-medium">Appuntamenti</th><th className="px-4 py-2 font-medium">Note</th><th className="px-4 py-2" /></tr>
                        </thead>
                        <tbody className="divide-y divide-slate-100">
                            {filtered.map((c) => (
                                <tr key={c.id}>
                                    <td className="px-4 py-2.5 font-medium">{c.lastName} {c.firstName}{c.hasAccount && <span className="ml-2 rounded-full bg-violet-50 px-2 py-0.5 text-[11px] font-normal text-violet-700">account</span>}</td>
                                    <td className="px-4 py-2.5 text-slate-600">{c.phoneNumber || '—'}<div className="text-xs text-slate-400">{c.email}</div></td>
                                    <td className="px-4 py-2.5">{c.appointmentsCount}</td>
                                    <td className="max-w-[16rem] truncate px-4 py-2.5 text-xs text-slate-500">{c.notes}</td>
                                    <td className="px-4 py-2.5 text-right"><button type="button" aria-label={`Apri scheda ${c.firstName} ${c.lastName}`} onClick={() => setEditing(c)} className="rounded p-1.5 text-slate-500 hover:bg-slate-100"><Pencil className="h-4 w-4" /></button></td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}

            {editing && <CustomerModal key={editing === 'new' ? 'new' : editing.id} salonId={salonId} tz={tz} customer={editing === 'new' ? undefined : editing} onClose={() => setEditing(null)} />}
        </div>
    );
}
