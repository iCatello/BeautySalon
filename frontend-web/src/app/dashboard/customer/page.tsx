import { auth } from "@/auth";
import { redirect } from "next/navigation";
import Link from "next/link";
import { getCustomerSalons } from "@/lib/api-client";
import { Calendar, Store } from "lucide-react";

export default async function CustomerDashboardPage() {
    const session = await auth();
    if (!session?.user) redirect("/login");

    let salons: Array<{ salonId: string; salonName: string; address: string; city: string }> = [];
    try {
        if (session.accessToken) {
            salons = await getCustomerSalons(session.accessToken);
        }
    } catch {
        // ignore
    }

    return (
        <div className="max-w-5xl mx-auto p-6">
            <div className="flex items-center justify-between mb-6">
                <div>
                    <h1 className="text-2xl font-bold text-slate-900">Area Cliente</h1>
                    <p className="text-sm text-slate-500">I tuoi saloni affiliati e le tue prenotazioni.</p>
                </div>
                <Link
                    href="/booking"
                    className="inline-flex items-center gap-2 bg-violet-600 hover:bg-violet-700 text-white text-sm font-medium px-4 py-2.5 rounded-lg"
                >
                    <Calendar className="w-4 h-4" /> Nuova Prenotazione
                </Link>
            </div>

            <div className="bg-white border border-slate-200 rounded-xl p-6">
                <h2 className="font-semibold text-slate-900 mb-4 flex items-center gap-2">
                    <Store className="w-5 h-5 text-violet-600" /> I miei Saloni
                </h2>
                {salons.length === 0 ? (
                    <p className="text-sm text-slate-500">
                        Non sei ancora affiliato a nessun salone. Scansiona il QR code di un salone o{" "}
                        <Link href="/booking" className="text-violet-600 hover:underline">prenota direttamente</Link>.
                    </p>
                ) : (
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
                        {salons.map((s) => (
                            <div key={s.salonId} className="p-4 border border-slate-200 rounded-lg flex items-center justify-between">
                                <div>
                                    <p className="font-medium text-slate-900">{s.salonName}</p>
                                    <p className="text-xs text-slate-500">{s.address} {s.city}</p>
                                </div>
                                <Link
                                    href={`/booking?salonId=${s.salonId}`}
                                    className="text-xs font-medium text-violet-600 hover:underline"
                                >
                                    Prenota
                                </Link>
                            </div>
                        ))}
                    </div>
                )}
            </div>
        </div>
    );
}
