'use client';

import { DAY_NAMES } from '@/types/api';
import { inputClass } from '@/components/ui';

export interface DayRow {
    open: boolean;
    start: string;
    end: string;
    hasBreak: boolean;
    breakStart: string;
    breakEnd: string;
}

/** Ordine di visualizzazione: lunedì … domenica (indici .NET: 1..6, 0). */
export const DISPLAY_ORDER = [1, 2, 3, 4, 5, 6, 0];

export const emptyWeek = (): DayRow[] =>
    Array.from({ length: 7 }, () => ({ open: false, start: '09:00', end: '19:00', hasBreak: false, breakStart: '13:00', breakEnd: '15:00' }));

const hhmm = (t?: string | null) => (t ? t.slice(0, 5) : '');

/** Righe API (HH:mm:ss) -> stato dell'editor. Con più righe nello stesso giorno si usa la prima. */
export function weekFromApi(
    rows: { dayOfWeek: number; a: string; b: string; c?: string | null; d?: string | null }[]
): DayRow[] {
    const week = emptyWeek();
    for (const r of rows) {
        if (week[r.dayOfWeek].open) continue;
        week[r.dayOfWeek] = {
            open: true,
            start: hhmm(r.a),
            end: hhmm(r.b),
            hasBreak: !!r.c && !!r.d,
            breakStart: hhmm(r.c) || '13:00',
            breakEnd: hhmm(r.d) || '15:00',
        };
    }
    return week;
}

export function weekToApi(week: DayRow[]) {
    return DISPLAY_ORDER.filter((d) => week[d].open).map((d) => ({
        dayOfWeek: d,
        a: `${week[d].start}:00`,
        b: `${week[d].end}:00`,
        c: week[d].hasBreak ? `${week[d].breakStart}:00` : null,
        d: week[d].hasBreak ? `${week[d].breakEnd}:00` : null,
    }));
}

export function validateWeek(week: DayRow[]): string | null {
    for (const d of DISPLAY_ORDER) {
        const r = week[d];
        if (!r.open) continue;
        if (!r.start || !r.end || r.start >= r.end) return `${DAY_NAMES[d]}: l'orario di fine deve essere dopo l'inizio.`;
        if (r.hasBreak) {
            if (!r.breakStart || !r.breakEnd || r.breakStart >= r.breakEnd) return `${DAY_NAMES[d]}: la fine pausa deve essere dopo l'inizio.`;
            if (r.breakStart <= r.start || r.breakEnd >= r.end) return `${DAY_NAMES[d]}: la pausa deve stare dentro l'orario.`;
        }
    }
    return null;
}

export default function WeekEditor({ week, onChange, closedLabel }: { week: DayRow[]; onChange: (w: DayRow[]) => void; closedLabel: string }) {
    const set = (day: number, patch: Partial<DayRow>) => onChange(week.map((r, i) => (i === day ? { ...r, ...patch } : r)));

    return (
        <div className="divide-y divide-slate-100 rounded-lg border border-slate-200 bg-white">
            {DISPLAY_ORDER.map((d) => {
                const r = week[d];
                return (
                    <div key={d} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-3 py-2.5">
                        <label className="flex w-36 items-center gap-2 text-sm font-medium text-slate-800">
                            <input type="checkbox" checked={r.open} onChange={(e) => set(d, { open: e.target.checked })} className="h-4 w-4 accent-violet-600" />
                            {DAY_NAMES[d]}
                        </label>

                        {!r.open ? (
                            <span className="text-xs text-slate-400">{closedLabel}</span>
                        ) : (
                            <>
                                <div className="flex items-center gap-1.5 text-sm">
                                    <input aria-label={`${DAY_NAMES[d]} inizio`} type="time" step={300} value={r.start} onChange={(e) => set(d, { start: e.target.value })} className={`${inputClass} !w-28`} />
                                    <span className="text-slate-400">–</span>
                                    <input aria-label={`${DAY_NAMES[d]} fine`} type="time" step={300} value={r.end} onChange={(e) => set(d, { end: e.target.value })} className={`${inputClass} !w-28`} />
                                </div>
                                <label className="flex items-center gap-1.5 text-xs text-slate-600">
                                    <input type="checkbox" checked={r.hasBreak} onChange={(e) => set(d, { hasBreak: e.target.checked })} className="h-3.5 w-3.5 accent-violet-600" />
                                    Pausa
                                </label>
                                {r.hasBreak && (
                                    <div className="flex items-center gap-1.5 text-sm">
                                        <input aria-label={`${DAY_NAMES[d]} inizio pausa`} type="time" step={300} value={r.breakStart} onChange={(e) => set(d, { breakStart: e.target.value })} className={`${inputClass} !w-28`} />
                                        <span className="text-slate-400">–</span>
                                        <input aria-label={`${DAY_NAMES[d]} fine pausa`} type="time" step={300} value={r.breakEnd} onChange={(e) => set(d, { breakEnd: e.target.value })} className={`${inputClass} !w-28`} />
                                    </div>
                                )}
                            </>
                        )}
                    </div>
                );
            })}
        </div>
    );
}
