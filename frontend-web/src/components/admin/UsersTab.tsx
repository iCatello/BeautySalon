'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Plus, Search, X } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { AdminSalon, AdminUser, AdminUserRole } from '@/types/api';
import { Field, Modal, Notice, inputClass, primaryButton, secondaryButton } from '@/components/ui';

const ROLE_LABEL: Record<string, string> = { Admin: 'Amministratore', SalonAdmin: 'Responsabile', Operator: 'Operatore', Customer: 'Cliente' };

function RoleModal({ title, user, salons, onClose }: { title: string; user?: AdminUser; salons: AdminSalon[]; onClose: () => void }) {
    const qc = useQueryClient();
    const [email, setEmail] = useState('');
    const [firstName, setFirstName] = useState('');
    const [lastName, setLastName] = useState('');
    const [roleName, setRoleName] = useState('SalonAdmin');
    const [salonId, setSalonId] = useState(salons[0]?.id ?? '');
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const needsSalon = roleName === 'SalonAdmin' || roleName === 'Operator';

    const save = useMutation({
        mutationFn: async () => {
            if (user) return apiClient.post(`/users/${user.id}/roles`, { roleName, salonId: needsSalon ? salonId : null });
            return apiClient.post('/users/invite', { email: email.trim(), firstName: firstName.trim() || null, lastName: lastName.trim() || null, roleName, salonId: needsSalon ? salonId : null });
        },
        onSuccess: () => {
            qc.invalidateQueries({ queryKey: ['admin-users'] });
            qc.invalidateQueries({ queryKey: ['admin-salons'] });
            setMessage({ kind: 'ok', text: user ? 'Ruolo assegnato.' : `Fatto: ${email.trim()} ottiene il ruolo al primo accesso con quell'account Google.` });
            if (!user) { setEmail(''); setFirstName(''); setLastName(''); }
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const valid = (user || /^\S+@\S+\.\S+$/.test(email.trim())) && (!needsSalon || !!salonId);

    return (
        <Modal title={title} onClose={onClose}>
            <div className="grid gap-4 sm:grid-cols-2">
                {!user && (
                    <>
                        <div className="sm:col-span-2"><Field label="Email (account Google)"><input type="email" value={email} onChange={(e) => setEmail(e.target.value)} className={inputClass} /></Field></div>
                        <Field label="Nome (facoltativo)"><input value={firstName} onChange={(e) => setFirstName(e.target.value)} className={inputClass} /></Field>
                        <Field label="Cognome (facoltativo)"><input value={lastName} onChange={(e) => setLastName(e.target.value)} className={inputClass} /></Field>
                    </>
                )}
                <Field label="Ruolo">
                    <select value={roleName} onChange={(e) => setRoleName(e.target.value)} className={inputClass}>
                        <option value="SalonAdmin">Responsabile di salone</option>
                        <option value="Operator">Operatore di salone</option>
                        <option value="Admin">Amministratore globale</option>
                    </select>
                </Field>
                {needsSalon && (
                    <Field label="Salone">
                        <select value={salonId} onChange={(e) => setSalonId(e.target.value)} className={inputClass}>
                            {salons.map((s) => <option key={s.id} value={s.id}>{s.name} – {s.city}</option>)}
                        </select>
                    </Field>
                )}
            </div>
            {roleName === 'Admin' && <div className="mt-3"><Notice kind="info">Un amministratore globale può gestire tutti i saloni e tutti gli utenti.</Notice></div>}
            <div className="mt-4 flex items-center gap-3">
                <button type="button" disabled={!valid || save.isPending} onClick={() => { setMessage(null); save.mutate(); }} className={primaryButton}>{save.isPending ? 'Salvataggio...' : user ? 'Assegna ruolo' : 'Invita'}</button>
                <button type="button" onClick={onClose} className={secondaryButton}>Chiudi</button>
            </div>
            {message && <div className="mt-3"><Notice kind={message.kind}>{message.text}</Notice></div>}
        </Modal>
    );
}

export default function UsersTab() {
    const qc = useQueryClient();
    const [search, setSearch] = useState('');
    const [roleFilter, setRoleFilter] = useState('');
    const [adding, setAdding] = useState<AdminUser | 'new' | null>(null);
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const { data: users = [], isLoading, isError } = useQuery<AdminUser[]>({
        queryKey: ['admin-users'],
        queryFn: async () => (await apiClient.get('/users')).data,
    });
    const { data: salons = [] } = useQuery<AdminSalon[]>({
        queryKey: ['admin-salons'],
        queryFn: async () => (await apiClient.get('/salons/admin/overview')).data,
    });
    const salonName = (id?: string | null) => salons.find((s) => s.id === id)?.name ?? 'salone eliminato';

    const refresh = () => qc.invalidateQueries({ queryKey: ['admin-users'] });
    const setActive = useMutation({
        mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) => apiClient.put(`/users/${id}/active`, { isActive }),
        onSuccess: refresh,
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });
    const removeRole = useMutation({
        mutationFn: async ({ userId, roleId }: { userId: string; roleId: string }) => apiClient.delete(`/users/${userId}/roles/${roleId}`),
        onSuccess: () => { refresh(); qc.invalidateQueries({ queryKey: ['admin-salons'] }); },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const q = search.trim().toLowerCase();
    const shown = users
        .filter((u) => !q || `${u.firstName} ${u.lastName} ${u.email}`.toLowerCase().includes(q))
        .filter((u) => !roleFilter || u.roles.some((r) => r.roleName === roleFilter));

    const badge = (u: AdminUser, r: AdminUserRole) => {
        const label = ROLE_LABEL[r.roleName] ?? r.roleName;
        const text = r.salonId ? `${label} · ${salonName(r.salonId)}` : label;
        const color = r.roleName === 'Admin' ? 'bg-red-50 text-red-700' : r.roleName === 'Customer' ? 'bg-slate-100 text-slate-600' : 'bg-violet-50 text-violet-700';
        return (
            <span key={r.id} className={`mr-1.5 mb-1 inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-medium ${color}`}>
                {text}
                {r.roleName !== 'Customer' && (
                    <button
                        type="button"
                        aria-label={`Togli il ruolo ${text} a ${u.email}`}
                        onClick={() => { setMessage(null); if (window.confirm(`Togliere il ruolo «${text}» a ${u.email}?`)) removeRole.mutate({ userId: u.id, roleId: r.id }); }}
                        className="rounded-full p-0.5 hover:bg-black/10"
                    >
                        <X className="h-3 w-3" />
                    </button>
                )}
            </span>
        );
    };

    return (
        <div>
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
                <div className="flex flex-wrap items-center gap-2">
                    <div className="relative">
                        <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-slate-400" />
                        <input aria-label="Cerca utente" placeholder="Cerca per nome o email" value={search} onChange={(e) => setSearch(e.target.value)} className={`${inputClass} !w-64 pl-9`} />
                    </div>
                    <select aria-label="Filtra per ruolo" value={roleFilter} onChange={(e) => setRoleFilter(e.target.value)} className={`${inputClass} !w-48`}>
                        <option value="">Tutti i ruoli</option>
                        {Object.entries(ROLE_LABEL).map(([k, v]) => <option key={k} value={k}>{v}</option>)}
                    </select>
                </div>
                <button type="button" onClick={() => { setMessage(null); setAdding('new'); }} className={primaryButton}><Plus className="h-4 w-4" /> Invita utente</button>
            </div>

            {message && <div className="mb-3"><Notice kind={message.kind}>{message.text}</Notice></div>}
            {isLoading && <p className="text-sm text-slate-400">Caricamento...</p>}
            {isError && <Notice kind="error">Non riesco a caricare gli utenti. Riprova tra poco.</Notice>}
            {!isLoading && !isError && shown.length === 0 && <p className="text-sm text-slate-500">Nessun utente trovato.</p>}

            {shown.length > 0 && (
                <div className="overflow-x-auto rounded-lg border border-slate-200 bg-white">
                    <table className="w-full text-left text-sm">
                        <thead className="bg-slate-50 text-xs text-slate-500">
                            <tr><th className="px-4 py-2 font-medium">Utente</th><th className="px-4 py-2 font-medium">Ruoli</th><th className="px-4 py-2 font-medium">Stato</th><th className="px-4 py-2" /></tr>
                        </thead>
                        <tbody className="divide-y divide-slate-100">
                            {shown.map((u) => (
                                <tr key={u.id} className={u.isActive ? '' : 'text-slate-400'}>
                                    <td className="px-4 py-2.5"><div className="font-medium">{`${u.firstName} ${u.lastName}`.trim() || '—'}</div><div className="text-xs text-slate-400">{u.email}</div></td>
                                    <td className="px-4 py-2.5">{u.roles.length === 0 ? <span className="text-xs text-slate-400">nessun ruolo</span> : u.roles.map((r) => badge(u, r))}</td>
                                    <td className="px-4 py-2.5">{u.isActive ? <span className="rounded-full bg-emerald-50 px-2 py-0.5 text-[11px] text-emerald-700">Attivo</span> : <span className="rounded-full bg-slate-100 px-2 py-0.5 text-[11px]">Disattivato</span>}</td>
                                    <td className="whitespace-nowrap px-4 py-2.5 text-right">
                                        <button type="button" onClick={() => { setMessage(null); setAdding(u); }} className="mr-2 text-xs font-medium text-violet-700 hover:underline">Aggiungi ruolo</button>
                                        <button
                                            type="button"
                                            disabled={setActive.isPending}
                                            onClick={() => { setMessage(null); if (u.isActive && !window.confirm(`Disattivare ${u.email}? Non potrà più usare sito né app.`)) return; setActive.mutate({ id: u.id, isActive: !u.isActive }); }}
                                            className="text-xs font-medium text-slate-600 hover:underline"
                                        >
                                            {u.isActive ? 'Disattiva' : 'Riattiva'}
                                        </button>
                                    </td>
                                </tr>
                            ))}
                        </tbody>
                    </table>
                </div>
            )}
            <p className="mt-3 text-xs text-slate-400">Non è possibile disattivare né togliere il ruolo all&apos;ultimo amministratore attivo.</p>

            {adding && (
                <RoleModal
                    key={adding === 'new' ? 'new' : adding.id}
                    title={adding === 'new' ? 'Invita un utente' : `Aggiungi un ruolo a ${adding.email}`}
                    user={adding === 'new' ? undefined : adding}
                    salons={salons.filter((s) => s.isActive)}
                    onClose={() => setAdding(null)}
                />
            )}
        </div>
    );
}
