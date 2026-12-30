'use client';

import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { apiClient } from '@/lib/api-client';
import { AdminSalon, AdminUser } from '@/types/api';
import SalonsTab from './SalonsTab';
import UsersTab from './UsersTab';

export default function AdminPanel() {
    const [tab, setTab] = useState<'saloni' | 'utenti'>('saloni');

    const { data: salons = [] } = useQuery<AdminSalon[]>({
        queryKey: ['admin-salons'],
        queryFn: async () => (await apiClient.get('/salons/admin/overview')).data,
    });
    const { data: users = [] } = useQuery<AdminUser[]>({
        queryKey: ['admin-users'],
        queryFn: async () => (await apiClient.get('/users')).data,
    });

    const cards: [string, number][] = [
        ['Saloni attivi', salons.filter((s) => s.isActive).length],
        ['Saloni senza responsabile', salons.filter((s) => s.isActive && s.managers.length === 0).length],
        ['Utenti', users.length],
        ['Clienti', users.filter((u) => u.roles.some((r) => r.roleName === 'Customer')).length],
    ];

    return (
        <div>
            <div className="mb-6 grid grid-cols-2 gap-3 md:grid-cols-4">
                {cards.map(([label, value]) => (
                    <div key={label} className="rounded-xl border border-slate-200 bg-white p-4">
                        <div className="text-2xl font-bold text-slate-900">{value}</div>
                        <div className="text-xs text-slate-500">{label}</div>
                    </div>
                ))}
            </div>

            <nav className="mb-5 flex gap-1 border-b border-slate-200" aria-label="Sezioni amministrazione">
                {([['saloni', 'Saloni'], ['utenti', 'Utenti e ruoli']] as const).map(([key, label]) => (
                    <button
                        key={key}
                        type="button"
                        onClick={() => setTab(key)}
                        className={`border-b-2 px-3 py-2 text-sm font-medium ${tab === key ? 'border-violet-600 text-violet-700' : 'border-transparent text-slate-500 hover:text-slate-800'}`}
                    >
                        {label}
                    </button>
                ))}
            </nav>

            {tab === 'saloni' ? <SalonsTab /> : <UsersTab />}
        </div>
    );
}
