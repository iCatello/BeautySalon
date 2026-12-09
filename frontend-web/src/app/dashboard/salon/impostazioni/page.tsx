'use client';

import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import QRCode from 'qrcode';
import { Copy, Download, Printer, RefreshCw } from 'lucide-react';
import { apiClient } from '@/lib/api-client';
import { apiErrorMessage } from '@/lib/format';
import { SalonDetail } from '@/types/api';
import { Field, Notice, dangerButton, inputClass, primaryButton, secondaryButton } from '@/components/ui';
import { useSalon } from '@/components/salon/SalonContext';

const SLOT_INTERVALS = [5, 10, 15, 20, 30, 60];

function SettingsForm({ detail }: { detail: SalonDetail }) {
    const qc = useQueryClient();
    const [f, setF] = useState({
        name: detail.name,
        address: detail.address,
        city: detail.city,
        phoneNumber: detail.phoneNumber ?? '',
        email: detail.email ?? '',
        description: detail.description ?? '',
        minAdvanceMinutes: String(detail.minAdvanceMinutes),
        maxAdvanceDays: String(detail.maxAdvanceDays),
        freeCancellationHours: String(detail.freeCancellationHours),
        slotIntervalMinutes: String(detail.slotIntervalMinutes),
    });
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: async () =>
            apiClient.put(`/salons/${detail.id}`, {
                name: f.name.trim(),
                address: f.address.trim(),
                city: f.city.trim(),
                phoneNumber: f.phoneNumber.trim() || null,
                email: f.email.trim() || null,
                description: f.description.trim() || null,
                isActive: detail.isActive,
                minAdvanceMinutes: Number(f.minAdvanceMinutes),
                maxAdvanceDays: Number(f.maxAdvanceDays),
                freeCancellationHours: Number(f.freeCancellationHours),
                slotIntervalMinutes: Number(f.slotIntervalMinutes),
            }),
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Impostazioni salvate.' });
            qc.invalidateQueries({ queryKey: ['salon-detail', detail.id] });
            qc.invalidateQueries({ queryKey: ['salons'] });
            qc.invalidateQueries({ queryKey: ['availability'] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const numbersOk =
        Number(f.minAdvanceMinutes) >= 0 && Number(f.maxAdvanceDays) >= 1 && Number(f.freeCancellationHours) >= 0 && SLOT_INTERVALS.includes(Number(f.slotIntervalMinutes));
    const canSave = f.name.trim() && f.address.trim() && f.city.trim() && numbersOk;
    const text = (key: keyof typeof f, label: string, hint?: string) => (
        <Field label={label} hint={hint}>
            <input value={f[key]} onChange={(e) => setF({ ...f, [key]: e.target.value })} className={inputClass} />
        </Field>
    );
    const num = (key: keyof typeof f, label: string, hint: string) => (
        <Field label={label} hint={hint}>
            <input type="number" min={0} value={f[key]} onChange={(e) => setF({ ...f, [key]: e.target.value })} className={inputClass} />
        </Field>
    );

    return (
        <section className="mb-10">
            <h2 className="mb-3 text-base font-semibold text-slate-900">Dati del salone</h2>
            <div className="grid gap-4 rounded-lg border border-slate-200 bg-white p-4 sm:grid-cols-2">
                {text('name', 'Nome')}
                {text('city', 'Città')}
                {text('address', 'Indirizzo')}
                {text('phoneNumber', 'Telefono')}
                {text('email', 'Email di contatto')}
                <div className="sm:col-span-2">
                    <Field label="Descrizione">
                        <textarea value={f.description} rows={3} onChange={(e) => setF({ ...f, description: e.target.value })} className={inputClass} />
                    </Field>
                </div>
            </div>

            <h2 className="mb-3 mt-6 text-base font-semibold text-slate-900">Regole di prenotazione</h2>
            <div className="grid gap-4 rounded-lg border border-slate-200 bg-white p-4 sm:grid-cols-2">
                {num('minAdvanceMinutes', 'Preavviso minimo (minuti)', 'Es. 60: non si prenota a meno di un\'ora dall\'inizio.')}
                {num('maxAdvanceDays', 'Prenotabile fino a (giorni)', 'Quanto in anticipo si può prenotare.')}
                {num('freeCancellationHours', 'Annullamento gratuito fino a (ore prima)', 'Oltre il limite il cliente deve chiamare il salone.')}
                <Field label="Intervallo tra gli orari proposti" hint="Gli orari partono da multipli di questo valore (es. 15 = :00, :15, :30, :45).">
                    <select value={f.slotIntervalMinutes} onChange={(e) => setF({ ...f, slotIntervalMinutes: e.target.value })} className={inputClass}>
                        {SLOT_INTERVALS.map((m) => (
                            <option key={m} value={m}>{m} minuti</option>
                        ))}
                    </select>
                </Field>
            </div>

            <div className="mt-3 flex items-center gap-3">
                <button type="button" disabled={!canSave || save.isPending} onClick={() => { setMessage(null); save.mutate(); }} className={primaryButton}>
                    {save.isPending ? 'Salvataggio...' : 'Salva impostazioni'}
                </button>
                {message && <Notice kind={message.kind}>{message.text}</Notice>}
            </div>
        </section>
    );
}

function QrSection({ detail }: { detail: SalonDetail }) {
    const qc = useQueryClient();
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    // Generato nel browser (serve l'indirizzo del sito): il codice non viene mai inviato a servizi esterni.
    const { data: qr } = useQuery({
        queryKey: ['qr', detail.joinCode],
        enabled: !!detail.joinCode,
        queryFn: async () => {
            const link = `${window.location.origin}/join/${detail.joinCode}`;
            const dataUrl = await QRCode.toDataURL(link, { width: 640, margin: 2, errorCorrectionLevel: 'M' });
            return { link, dataUrl };
        },
    });

    const regenerate = useMutation({
        mutationFn: async () => apiClient.post(`/salons/${detail.id}/qr/regenerate`),
        onSuccess: () => {
            setMessage({ kind: 'ok', text: 'Nuovo codice generato. Il QR stampato in precedenza non funziona più.' });
            qc.invalidateQueries({ queryKey: ['salon-detail', detail.id] });
        },
        onError: (e) => setMessage({ kind: 'error', text: apiErrorMessage(e) }),
    });

    const copy = async () => {
        if (!qr) return;
        try {
            await navigator.clipboard.writeText(qr.link);
            setMessage({ kind: 'ok', text: 'Link copiato.' });
        } catch {
            setMessage({ kind: 'error', text: 'Copia non riuscita: seleziona il link e copialo a mano.' });
        }
    };

    const print = () => {
        if (!qr) return;
        const w = window.open('', '_blank', 'width=700,height=900');
        if (!w) return setMessage({ kind: 'error', text: 'Il browser ha bloccato la finestra di stampa.' });
        const esc = (s: string) => s.replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);
        w.document.write(
            `<!doctype html><title>QR ${esc(detail.name)}</title><body style="font-family:sans-serif;text-align:center;padding:40px">` +
                `<h1 style="margin:0 0 8px">${esc(detail.name)}</h1><p style="margin:0 0 24px;color:#555">Inquadra il codice per registrarti e prenotare</p>` +
                `<img src="${qr.dataUrl}" style="width:420px;height:420px" alt="QR code"/>` +
                `<p style="margin-top:24px;color:#777;font-size:13px">${esc(qr.link)}</p></body>`
        );
        w.document.close();
        w.focus();
        w.print();
    };

    return (
        <section>
            <h2 className="text-base font-semibold text-slate-900">QR code di registrazione</h2>
            <p className="mb-3 text-xs text-slate-500">Esponilo in salone: il cliente lo inquadra, accede con Google e viene registrato come cliente del tuo salone.</p>

            {!detail.joinCode ? (
                <Notice kind="info">Nessun codice disponibile per questo salone.</Notice>
            ) : (
                <div className="flex flex-wrap items-start gap-6 rounded-lg border border-slate-200 bg-white p-4">
                    {qr ? (
                        // eslint-disable-next-line @next/next/no-img-element
                        <img src={qr.dataUrl} alt={`QR code del salone ${detail.name}`} className="h-56 w-56 rounded-lg border border-slate-200" />
                    ) : (
                        <div className="h-56 w-56 animate-pulse rounded-lg bg-slate-100" />
                    )}
                    <div className="min-w-[16rem] flex-1 space-y-3">
                        <p className="break-all rounded bg-slate-50 p-2 font-mono text-xs text-slate-600">{qr?.link ?? '...'}</p>
                        <div className="flex flex-wrap gap-2">
                            <button type="button" onClick={copy} disabled={!qr} className={secondaryButton}><Copy className="h-4 w-4" /> Copia link</button>
                            {qr && (
                                <a href={qr.dataUrl} download={`qr-${detail.name.replace(/[^a-z0-9]+/gi, '-').toLowerCase()}.png`} className={secondaryButton}>
                                    <Download className="h-4 w-4" /> Scarica PNG
                                </a>
                            )}
                            <button type="button" onClick={print} disabled={!qr} className={secondaryButton}><Printer className="h-4 w-4" /> Stampa</button>
                        </div>
                        <button
                            type="button"
                            disabled={regenerate.isPending}
                            onClick={() => window.confirm('Generare un nuovo codice? Il QR attuale smetterà di funzionare e dovrai ristamparlo.') && regenerate.mutate()}
                            className={dangerButton}
                        >
                            <RefreshCw className="h-4 w-4" /> Rigenera codice
                        </button>
                        {message && <Notice kind={message.kind}>{message.text}</Notice>}
                    </div>
                </div>
            )}
        </section>
    );
}

export default function SettingsPage() {
    const { salonId } = useSalon();
    const { data: detail } = useQuery<SalonDetail>({
        queryKey: ['salon-detail', salonId],
        queryFn: async () => (await apiClient.get(`/salons/${salonId}`)).data,
        enabled: !!salonId,
    });

    if (!detail) return <p className="text-sm text-slate-400">Caricamento...</p>;

    return (
        <div className="max-w-4xl">
            <SettingsForm key={detail.id} detail={detail} />
            <QrSection detail={detail} />
        </div>
    );
}
