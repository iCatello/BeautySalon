'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { ReactNode } from 'react';
import { SalonProvider, useSalon } from './SalonContext';
import { Notice } from '@/components/ui';

const TABS = [
    { href: '/dashboard/salon', label: 'Agenda' },
    { href: '/dashboard/salon/clienti', label: 'Clienti' },
    { href: '/dashboard/salon/servizi', label: 'Servizi' },
    { href: '/dashboard/salon/operatori', label: 'Operatori' },
    { href: '/dashboard/salon/orari', label: 'Orari e chiusure' },
    { href: '/dashboard/salon/impostazioni', label: 'QR e impostazioni' },
];

function Shell({ children }: { children: ReactNode }) {
    const pathname = usePathname();
    const { salons, salon, setSalonId, isLoading } = useSalon();

    return (
        <div className="mx-auto max-w-7xl p-4 md:p-6">
            <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
                <h1 className="text-xl font-bold text-slate-900">Gestione salone</h1>
                {salons.length > 1 && (
                    <label className="flex items-center gap-2 text-sm text-slate-600">
                        Salone
                        <select
                            value={salon?.id ?? ''}
                            onChange={(e) => setSalonId(e.target.value)}
                            className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm"
                        >
                            {salons.map((s) => (
                                <option key={s.id} value={s.id}>
                                    {s.name} – {s.city}
                                </option>
                            ))}
                        </select>
                    </label>
                )}
                {salons.length === 1 && salon && <span className="text-sm text-slate-500">{salon.name} – {salon.city}</span>}
            </div>

            <nav className="mb-6 flex gap-1 overflow-x-auto border-b border-slate-200" aria-label="Sezioni del salone">
                {TABS.map((t) => {
                    const active = t.href === '/dashboard/salon' ? pathname === t.href : pathname.startsWith(t.href);
                    return (
                        <Link
                            key={t.href}
                            href={t.href}
                            className={`whitespace-nowrap border-b-2 px-3 py-2 text-sm font-medium ${active ? 'border-violet-600 text-violet-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`}
                        >
                            {t.label}
                        </Link>
                    );
                })}
            </nav>

            {isLoading ? (
                <p className="text-sm text-slate-400">Caricamento...</p>
            ) : !salon ? (
                <Notice kind="info">Nessun salone da gestire. Se dovresti averne uno, chiedi all&apos;amministratore di assegnartelo.</Notice>
            ) : (
                children
            )}
        </div>
    );
}

export default function SalonShell({ children }: { children: ReactNode }) {
    return (
        <SalonProvider>
            <Shell>{children}</Shell>
        </SalonProvider>
    );
}
