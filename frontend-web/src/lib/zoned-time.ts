/**
 * Date e orari nel fuso orario del SALONE (mai quello del browser).
 * Le date sono stringhe "yyyy-MM-dd", gli orari "HH:mm".
 */

function offsetMs(timestamp: number, timeZone: string): number {
    const parts = new Intl.DateTimeFormat("en-US", {
        timeZone,
        hourCycle: "h23",
        year: "numeric",
        month: "2-digit",
        day: "2-digit",
        hour: "2-digit",
        minute: "2-digit",
        second: "2-digit",
    }).formatToParts(new Date(timestamp));

    const get = (type: string) => Number(parts.find((p) => p.type === type)?.value);
    const asUtc = Date.UTC(get("year"), get("month") - 1, get("day"), get("hour"), get("minute"), get("second"));
    return asUtc - Math.floor(timestamp / 1000) * 1000;
}

/** Data e ora locali del salone -> istante UTC in formato ISO (gestisce il cambio ora legale). */
export function zonedToUtcIso(date: string, time: string, timeZone: string): string {
    const [y, m, d] = date.split("-").map(Number);
    const [hh, mm] = time.split(":").map(Number);
    const guess = Date.UTC(y, m - 1, d, hh, mm);

    const first = guess - offsetMs(guess, timeZone);
    const second = guess - offsetMs(first, timeZone);
    return new Date(second).toISOString();
}

/** Minuti trascorsi dalla mezzanotte locale del salone (0-1439). */
export function localMinutes(iso: string, timeZone: string): number {
    const parts = new Intl.DateTimeFormat("en-US", { timeZone, hourCycle: "h23", hour: "2-digit", minute: "2-digit" }).formatToParts(new Date(iso));
    const h = Number(parts.find((p) => p.type === "hour")?.value);
    const m = Number(parts.find((p) => p.type === "minute")?.value);
    return h * 60 + m;
}

/** Data locale yyyy-MM-dd di un istante nel fuso del salone. */
export function localDate(iso: string, timeZone: string): string {
    return new Intl.DateTimeFormat("en-CA", { timeZone, year: "numeric", month: "2-digit", day: "2-digit" }).format(new Date(iso));
}

export function addDays(date: string, days: number): string {
    const [y, m, d] = date.split("-").map(Number);
    return new Date(Date.UTC(y, m - 1, d + days)).toISOString().slice(0, 10);
}

/** 0 = domenica ... 6 = sabato (come DayOfWeek di .NET). */
export function weekdayOf(date: string): number {
    const [y, m, d] = date.split("-").map(Number);
    return new Date(Date.UTC(y, m - 1, d)).getUTCDay();
}

export function minutesToTime(totalMinutes: number): string {
    const h = Math.floor(totalMinutes / 60);
    const m = totalMinutes % 60;
    return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}`;
}

export function timeToMinutes(time: string): number {
    const [h, m] = time.split(":").map(Number);
    return h * 60 + m;
}
