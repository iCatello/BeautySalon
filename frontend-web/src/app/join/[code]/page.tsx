import { auth } from "@/auth";
import Link from "next/link";
import { Store, ArrowRight } from "lucide-react";

const API_BASE_URL = process.env.INTERNAL_API_URL || process.env.NEXT_PUBLIC_API_URL || "http://backend:8080/api";

export default async function JoinSalonPage({ params }: { params: Promise<{ code: string }> }) {
    const { code } = await params;
    const session = await auth();

    let salon: { id: string; name: string; address: string; city: string; description?: string } | null = null;
    try {
        const res = await fetch(`${API_BASE_URL}/salons/join/${encodeURIComponent(code)}`, { cache: "no-store" });
        if (res.ok) salon = await res.json();
    } catch {
        // ignore
    }

    if (!salon) {
        return (
            <div className="max-w-lg mx-auto mt-16 p-6 bg-white rounded-2xl border border-slate-200 text-center">
                <h1 className="text-xl font-bold text-slate-900 mb-2">Codice QR non valido</h1>
                <p className="text-sm text-slate-500 mb-6">Il codice di invito non corrisponde a nessun salone attivo.</p>
                <Link href="/" className="text-sm font-medium text-violet-600 hover:underline">
                    Torna alla Home
                </Link>
            </div>
        );
    }

    if (session?.accessToken) {
        try {
            await fetch(`${API_BASE_URL}/salons/join/${encodeURIComponent(code)}`, {
                method: "POST",
                headers: { Authorization: `Bearer ${session.accessToken}` },
            });
        } catch {
            // ignore
        }
    }

    return (
        <div className="max-w-lg mx-auto mt-16 p-8 bg-white rounded-2xl border border-slate-200 shadow-sm text-center">
            <div className="w-12 h-12 rounded-xl bg-violet-100 text-violet-700 flex items-center justify-center mx-auto mb-4">
                <Store className="w-6 h-6" />
            </div>
            <h1 className="text-2xl font-bold text-slate-900 mb-1">{salon.name}</h1>
            <p className="text-sm text-slate-500 mb-4">{salon.address}, {salon.city}</p>
            {salon.description && <p className="text-sm text-slate-600 mb-6">{salon.description}</p>}

            {session?.user ? (
                <Link
                    href={`/booking?salonId=${salon.id}`}
                    className="inline-flex items-center gap-2 bg-violet-600 hover:bg-violet-700 text-white font-medium px-6 py-3 rounded-xl transition-colors"
                >
                    <span>Prenota ora in questo salone</span>
                    <ArrowRight className="w-4 h-4" />
                </Link>
            ) : (
                <Link
                    href={`/login?callbackUrl=/join/${code}`}
                    className="inline-flex items-center gap-2 bg-slate-900 hover:bg-slate-800 text-white font-medium px-6 py-3 rounded-xl transition-colors"
                >
                    <span>Accedi e registrati</span>
                    <ArrowRight className="w-4 h-4" />
                </Link>
            )}
        </div>
    );
}
