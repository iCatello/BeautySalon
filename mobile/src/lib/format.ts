/** Date e orari nel fuso orario del SALONE (non in quello del telefono). */
const DEFAULT_TZ = 'Europe/Rome';

export function formatTime(iso: string, timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat('it-IT', { hour: '2-digit', minute: '2-digit', timeZone }).format(new Date(iso));
}

export function formatDate(iso: string, timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat('it-IT', { weekday: 'long', day: 'numeric', month: 'long', timeZone }).format(new Date(iso));
}

export function formatShortDate(date: string): string {
    return new Intl.DateTimeFormat('it-IT', { weekday: 'short', day: 'numeric', month: 'short', timeZone: 'UTC' }).format(new Date(`${date}T12:00:00Z`));
}

/** Data odierna (yyyy-MM-dd) nel fuso indicato. */
export function todayInZone(timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat('en-CA', { year: 'numeric', month: '2-digit', day: '2-digit', timeZone }).format(new Date());
}

export function euro(value: number): string {
    return `${value.toFixed(2).replace('.', ',')} €`;
}
