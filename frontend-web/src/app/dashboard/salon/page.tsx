import { auth } from "@/auth";
import { redirect } from "next/navigation";
import { hasRole, isSystemAdmin } from "@/lib/auth-utils";
import { Store, Calendar, QrCode, Scissors, Users } from "lucide-react";

export default async function SalonDashboardPage() {
    const session = await auth();
    if (!session?.user) redirect("/login");

    const roles = session.user.roles || [];
    if (!hasRole(roles, "SalonAdmin") && !isSystemAdmin(roles)) {
        redirect("/dashboard");
    }

    return (
        <div className="max-w-6xl mx-auto p-6">
            <h1 className="text-2xl font-bold text-slate-900 mb-2">Gestione Salone</h1>
            <p className="text-sm text-slate-500 mb-8">
                Configura servizi, operatori, orari di apertura, chiusure, appuntamenti e QR code del salone.
            </p>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
                <div className="bg-white border border-slate-200 rounded-xl p-5">
                    <Calendar className="w-6 h-6 text-violet-600 mb-2" />
                    <h2 className="font-semibold text-slate-900">Agenda & Appuntamenti</h2>
                    <p className="text-xs text-slate-500 mt-1">Visualizza e gestisci gli appuntamenti di tutti gli operatori.</p>
                </div>
                <div className="bg-white border border-slate-200 rounded-xl p-5">
                    <Scissors className="w-6 h-6 text-violet-600 mb-2" />
                    <h2 className="font-semibold text-slate-900">Servizi & Listino</h2>
                    <p className="text-xs text-slate-500 mt-1">Definisci prezzi, durate, tempi di posa e buffer.</p>
                </div>
                <div className="bg-white border border-slate-200 rounded-xl p-5">
                    <Users className="w-6 h-6 text-violet-600 mb-2" />
                    <h2 className="font-semibold text-slate-900">Operatori & Turni</h2>
                    <p className="text-xs text-slate-500 mt-1">Gestisci lo staff, gli orari settimanali e le assenze.</p>
                </div>
                <div className="bg-white border border-slate-200 rounded-xl p-5">
                    <Store className="w-6 h-6 text-violet-600 mb-2" />
                    <h2 className="font-semibold text-slate-900">Orari & Chiusure</h2>
                    <p className="text-xs text-slate-500 mt-1">Imposta apertura/chiusura settimanale e festività.</p>
                </div>
                <div className="bg-white border border-slate-200 rounded-xl p-5">
                    <QrCode className="w-6 h-6 text-violet-600 mb-2" />
                    <h2 className="font-semibold text-slate-900">QR Code Salone</h2>
                    <p className="text-xs text-slate-500 mt-1">Visualizza e rigenera il codice QR di registrazione clienti.</p>
                </div>
            </div>
        </div>
    );
}
