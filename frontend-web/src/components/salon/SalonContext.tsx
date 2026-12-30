'use client';

import { createContext, ReactNode, useContext, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useSession } from 'next-auth/react';
import { apiClient } from '@/lib/api-client';
import { Salon } from '@/types/api';

interface SalonContextValue {
    salons: Salon[];
    salon: Salon | undefined;
    salonId: string;
    tz: string;
    setSalonId: (id: string) => void;
    isLoading: boolean;
}

const SalonContext = createContext<SalonContextValue | null>(null);
export const SALON_STORAGE_KEY = 'beautysalon.backoffice.salonId';
const STORAGE_KEY = SALON_STORAGE_KEY;

export function SalonProvider({ children }: { children: ReactNode }) {
    const { data: session } = useSession();
    const roles = session?.user?.roles ?? [];
    const isAdmin = roles.some((r) => r.roleName === 'Admin');
    const managed = roles.filter((r) => r.roleName === 'SalonAdmin' && r.salonId).map((r) => r.salonId as string);

    const { data: all = [], isLoading } = useQuery<Salon[]>({
        queryKey: ['salons'],
        queryFn: async () => (await apiClient.get('/salons')).data,
    });

    // L'Admin gestisce tutti i saloni, il SalonAdmin solo i propri
    const salons = isAdmin ? all : all.filter((s) => managed.includes(s.id));

    // Salone scelto l'ultima volta (la pagina si mostra solo dopo il caricamento dei saloni: nessun mismatch di idratazione)
    const [chosen, setChosen] = useState<string>(() =>
        typeof window === 'undefined' ? '' : (window.localStorage.getItem(STORAGE_KEY) ?? '')
    );

    const salon = salons.find((s) => s.id === chosen) ?? salons[0];

    const setSalonId = (id: string) => {
        setChosen(id);
        window.localStorage.setItem(STORAGE_KEY, id);
    };

    const value: SalonContextValue = {
        salons,
        salon,
        salonId: salon?.id ?? '',
        tz: salon?.timeZoneId || 'Europe/Rome',
        setSalonId,
        isLoading,
    };

    return <SalonContext.Provider value={value}>{children}</SalonContext.Provider>;
}

export function useSalon(): SalonContextValue {
    const ctx = useContext(SalonContext);
    if (!ctx) throw new Error('useSalon va usato dentro SalonProvider');
    return ctx;
}
