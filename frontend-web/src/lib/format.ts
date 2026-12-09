/** Formattazione di date/ore nel fuso orario del SALONE (non in quello del browser). */

const DEFAULT_TZ = "Europe/Rome";

export function formatTime(iso: string, timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat("it-IT", { hour: "2-digit", minute: "2-digit", timeZone }).format(new Date(iso));
}

export function formatDate(iso: string, timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat("it-IT", {
        weekday: "long",
        day: "numeric",
        month: "long",
        year: "numeric",
        timeZone,
    }).format(new Date(iso));
}

/** Data odierna (yyyy-MM-dd) nel fuso indicato: serve come minimo del selettore data. */
export function todayInZone(timeZone: string = DEFAULT_TZ): string {
    return new Intl.DateTimeFormat("en-CA", { year: "numeric", month: "2-digit", day: "2-digit", timeZone }).format(new Date());
}

/** Messaggio leggibile da un errore axios dell'API (stringa o ProblemDetails). */
export function apiErrorMessage(error: unknown, fallback = "Operazione non riuscita. Riprova."): string {
    const data = (error as { response?: { data?: unknown } })?.response?.data;
    if (typeof data === "string" && data.trim()) return data;
    const title = (data as { title?: string } | undefined)?.title;
    return title || fallback;
}
