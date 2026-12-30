'use client';

import { useState } from 'react';
import { useRouter } from 'next/navigation';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Settings, UserPlus } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { AdminSalon } from '@/types/api';
import { Field, Modal, Notice, inputClass, primaryButton, secondaryButton } from '@/components/ui';
import { SALON_STORAGE_KEY } from '@/components/salon/SalonContext';

function NewSalonModal({ onClose, onCreated }: { onClose: () => void; onCreated: (salon: { id: string; name: string }) => void }) {
    const qc = useQueryClient();
    const [f, setF] = useState({ name: '', address: '', city: '', phone: '', email: '', description: '' });
    const [error, setError] = useState<string | null>(null);

    const create = useMutation({
        mutationFn: async () =>
            (await apiClient.post('/salons', {
                name: f.name.trim(), address: f.address.trim(), city: f.city.trim(),
                phoneNumber: f.phone.trim() || null, email: f.email.trim() || null, description: f.description.trim() || null,
            })).data as { id: string; name: string },
        onSuccess: (salon) => {
            qc.invalidateQueries({ queryKey: ['admin-salons'] });
            qc.invalidateQueries({ queryKey: ['salons'] });
            onCreated(salon);
        },
        onError: (e) => setError(apiErrorMessage(e)),
    });

    const text = (key: keyof typeof f, label: string, type = 'text') => (
        <Field label={label}>
            <input type={type} value={f[key]} onChange={(e) => setF({ ...f, [key]: e.target.value })} className={inputClass} />
        </Field>
    );

    return (
        <Modal title="Nuovo salone" onClose={onClose}>
            <div className="grid gap-4 sm:grid-cols-2">
                <div className="sm:col-span-2">{text('name', 'Nome del salone')}</div>
                {text('address', 'Indirizzo')}
                {text('city', 'Città')}
                {text('phone', 'Telefono')}
                {text('email', 'Email di contatto', 'email')}
                <div className="sm:col-span-2">
                    <Field label="Descrizione (facoltativa)">
                        <textarea rows={2} value={f.description} onChange={(e) => setF({ ...f, description: e.target.value })} className={inputClass} />
                    </Field>
                </div>
            </div>
            <p className="mt-3 text-xs text-slate-500">Dopo la creazione potrai invitare il responsabile, che imposterà orari, servizi e operatori dal proprio backoffice.</p>
            <div className="mt-4 flex items-center gap-3">
                <button type="button" disabled={!f.name.trim() || !f.address.trim() || !f.city.trim() || create.isPending} onClick={() => { setError(null); create.mutate(); }} className={primaryButton}>
                    {create.isPending ? 'Creazione...' : 'Crea salone'}
                </button>
                {error && <Notice kind="error">{error}</Notice>}
            </div>
        </Modal>
    );
}

export function InviteManagerModal({ salon, onClose }: { salon: { id: string; name: string }; onClose: () => void }) {
    const qc = useQueryClient();
    const [f, setF] = useState({ email: '', firstName: '', lastName: '' });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const invite = useMutation({
        mutationFn: async () =>
            apiClient.post('/users/invite', {
                email: f.email.trim(), firstName: f.firstName.trim() || null, lastName: f.lastName.trim() || null, roleName: 'SalonAdmin', salonId: salon.id,
            }),
        onSuccess: () => {
            qc.invalidateQueries({ queryKey: ['admin-salons'] });
            qc.invalidateQueries({ queryKey: ['admin-users'] });
            setMessage({ kind: 'ok', text: `Fatto. ${f.email.trim()} diventa responsabile di ${salon.name} al primo accesso con quell'account Google.` });
            setF({ email: '', firstName: '', lastName: '' });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    return (
        <Modal title={`Invita il responsabile di ${salon.name}`} onClose={onClose}>
            <p className="mb-4 text-xs text-slate-500">Inserisci l&apos;email dell&apos;account <strong>Google</strong> della persona: al primo accesso avrà accesso al backoffice di questo salone.</p>
            <div className="grid gap-4 sm:grid-cols-2">
                <div className="sm:col-span-2">
                    <Field label="Email"><input type="email" value={f.email} onChange={(e) => setF({ ...f, email: e.target.value })} className={inputClass} /></Field>
                </div>
                <Field label="Nome (facoltativo)"><input value={f.firstName} onChange={(e) => setF({ ...f, firstName: e.target.value })} className={inputClass} /></Field>
                <Field label="Cognome (facoltativo)"><input value={f.lastName} onChange={(e) => setF({ ...f, lastName: e.target.value })} className={inputClass} /></Field>
            </div>
            <div className="mt-4 flex items-center gap-3">
                <button type="button" disabled={!/^\S+@\S+\.\S+$/.test(f.email.trim()) || invite.isPending} onClick={() => { setMessage(null); invite.mutate(); }} className={primaryButton}>
                    {invite.isPending ? 'Invio...' : 'Invita'}
                </button>
                <button type="button" onClick={onClose} className={secondaryButton}>Chiudi</button>
            </div>
            {message && <div className="mt-3"><Notice kind={message.kind}>{message.text}</Notice></div>}
        </Modal>
    );
}

export default function SalonsTab() {
    const router = useRouter();
    const qc = useQueryClient();
    const [creating, setCreating] = useState(false);
    const [inviting, setInviting] = useState<{ id: string; name: string } | null>(null);
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const { data: salons = [], isLoading, isError } = useQuery<AdminSalon[]>({
        queryKey: ['admin-salons'],
        queryFn: async () => (await apiClient.get('/salons/admin/overview')).data,
    });

    const setActive = useMutation({
        mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) => apiClient.put(`/salons/${id}/active`, { isActive }),
        onSuccess: () => {
            qc.invalidateQueries({ queryKey: ['admin-salons'] });
            qc.invalidateQueries({ queryKey: ['salons'] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    // Apre il backoffice del salone scelto
    const manage = (id: string) => {
        window.localStorage.setItem(SALON_STORAGE_KEY, id);
        router.push('/dashboard/salon');
    };

    return (
        <div>
            <div className="mb-4 flex items-center justify-between gap-3">
                <p className="text-sm text-slate-500">Tutti i saloni della piattaforma, anche quelli disattivati.</p>
                <button type="button" onClick={() => { setMessage(null); setCreating(true); }} className={primaryButton}><Plus className="h-4 w-4" /> Nuovo salone</button>
            </div>

            {message && <div className="mb-3"><Notice kind={message.kind}>{message.text}</Notice></div>}
            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {isError && <Notice kind="error">Non riesco a caricare i saloni. Riprova tra poco.</Notice>}
            {!isLoading && !isError && salons.length === 0 && <Notice kind="info">Nessun salone ancora. Crea il primo con «Nuovo salone».</Notice>}

            <div className="grid gap-4 md:grid-cols-2">
                {salons.map((s) => (
                    <div key={s.id} className={`rounded-xl border bg-white p-4 ${s.isActive ? 'border-slate-200' : 'border-slate-200 opacity-70'}`}>
                        <div className="flex items-start justify-between gap-2">
                            <div>
                                <h3 className="font-semibold text-slate-900">{s.name}</h3>
                                <p className="text-xs text-slate-500">{s.address}, {s.city}</p>
                            </div>
                            <span className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${s.isActive ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}>{s.isActive ? 'Attivo' : 'Disattivato'}</span>
                        </div>

                        <dl className="mt-3 grid grid-cols-3 gap-2 text-center">
                            {[['Operatori', s.operatorsCount], ['Servizi', s.servicesCount], ['Clienti', s.customersCount]].map(([label, n]) => (
                                <div key={label as string} className="rounded-lg bg-slate-50 py-2">
                                    <dd className="text-lg font-bold text-slate-900">{n}</dd>
                                    <dt className="text-[11px] text-slate-500">{label}</dt>
                                </div>
                            ))}
                        </dl>

                        <div className="mt-3 text-xs">
                            <span className="font-medium text-slate-600">Responsabili: </span>
                            {s.managers.length === 0 ? (
                                <span className="text-amber-700">nessuno: invita qualcuno</span>
                            ) : (
                                s.managers.map((m) => (
                                    <span key={m.userId} className={`mr-2 ${m.isActive ? 'text-slate-700' : 'text-slate-400 line-through'}`}>{`${m.firstName} ${m.lastName}`.trim() || m.email}</span>
                                ))
                            )}
                        </div>

                        <div className="mt-4 flex flex-wrap gap-2">
                            <button type="button" onClick={() => manage(s.id)} className={secondaryButton}><Settings className="h-4 w-4" /> Gestisci</button>
                            <button type="button" onClick={() => setInviting({ id: s.id, name: s.name })} className={secondaryButton}><UserPlus className="h-4 w-4" /> Invita responsabile</button>
                            <button
                                type="button"
                                disabled={setActive.isPending}
                                onClick={() => {
                                    setMessage(null);
                                    if (s.isActive && !window.confirm(`Disattivare "${s.name}"? Sparirà dall'elenco pubblico e non riceverà nuove prenotazioni. I dati restano.`)) return;
                                    setActive.mutate({ id: s.id, isActive: !s.isActive });
                                }}
                                className={secondaryButton}
                            >
                                {s.isActive ? 'Disattiva' : 'Riattiva'}
                            </button>
                        </div>
                    </div>
                ))}
            </div>

            {creating && (
                <NewSalonModal
                    onClose={() => setCreating(false)}
                    onCreated={(salon) => { setCreating(false); setInviting(salon); setMessage({ kind: 'ok', text: `Salone «${salon.name}» creato. Ora invita il responsabile.` }); }}
                />
            )}
            {inviting && <InviteManagerModal salon={inviting} onClose={() => setInviting(null)} />}
        </div>
    );
}
