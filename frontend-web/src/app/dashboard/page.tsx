import { auth } from "@/auth";
import { redirect } from "next/navigation";
import Link from "next/link";
import { ShieldCheck, Store, Calendar, UserCheck } from "lucide-react";
import { isSystemAdmin, hasRole } from "@/lib/auth-utils";

export default async function DashboardPage() {
    const session = await auth();

    if (!session?.user) {
        redirect("/login");
    }

    const roles = session.user.roles || [];
    const isAdmin = isSystemAdmin(roles);
    const isSalonAdmin = hasRole(roles, "SalonAdmin");
    const isOperator = hasRole(roles, "Operator");
    const isCustomer = hasRole(roles, "Customer") || roles.length === 0;

    return (
        <div className="max-w-5xl mx-auto p-6">
            <div className="mb-8">
                <h1 className="text-2xl font-bold text-slate-900">
                    Benvenuto, {session.user.name || session.user.email}
                </h1>
                <p className="text-sm text-slate-500">
                    Pannello principale: seleziona l&apos;area a cui desideri accedere.
                </p>
            </div>

            <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
                {/* Sezione Admin di Sistema */}
                {isAdmin && (
                    <div className="border border-red-200 bg-red-50/40 rounded-xl p-5 flex flex-col justify-between shadow-sm">
                        <div>
                            <div className="flex items-center gap-2 mb-2 text-red-700">
                                <ShieldCheck className="w-6 h-6" />
                                <h2 className="font-semibold text-lg">Amministrazione Globale</h2>
                            </div>
                            <p className="text-sm text-slate-600">
                                Gestisci tutti i saloni, gli utenti registrati, i ruoli di sistema e i report generali.
                            </p>
                        </div>
                        <Link
                            href="/dashboard/admin"
                            className="mt-6 inline-block text-center text-sm font-medium bg-red-700 text-white py-2 px-4 rounded-lg hover:bg-red-800 transition-colors"
                        >
                            Accedi al Pannello Admin
                        </Link>
                    </div>
                )}

                {/* Sezione Gestione Salone (SalonAdmin) */}
                {isSalonAdmin && (
                    <div className="border border-blue-200 bg-blue-50/40 rounded-xl p-5 flex flex-col justify-between shadow-sm">
                        <div>
                            <div className="flex items-center gap-2 mb-2 text-blue-700">
                                <Store className="w-6 h-6" />
                                <h2 className="font-semibold text-lg">Gestione Salone</h2>
                            </div>
                            <p className="text-sm text-slate-600">
                                Gestisci orari, listino servizi, operatori e impostazioni della tua sede.
                            </p>
                        </div>
                        <Link
                            href="/dashboard/salon"
                            className="mt-6 inline-block text-center text-sm font-medium bg-blue-700 text-white py-2 px-4 rounded-lg hover:bg-blue-800 transition-colors"
                        >
                            Gestisci Salone
                        </Link>
                    </div>
                )}

                {/* Sezione Operatore / Staff */}
                {isOperator && (
                    <div className="border border-amber-200 bg-amber-50/40 rounded-xl p-5 flex flex-col justify-between shadow-sm">
                        <div>
                            <div className="flex items-center gap-2 mb-2 text-amber-700">
                                <UserCheck className="w-6 h-6" />
                                <h2 className="font-semibold text-lg">Area Operatore</h2>
                            </div>
                            <p className="text-sm text-slate-600">
                                Visualizza la tua agenda giornaliera, turni, appuntamenti e assenze.
                            </p>
                        </div>
                        <Link
                            href="/dashboard/operator"
                            className="mt-6 inline-block text-center text-sm font-medium bg-amber-700 text-white py-2 px-4 rounded-lg hover:bg-amber-800 transition-colors"
                        >
                            La mia Agenda
                        </Link>
                    </div>
                )}

                {/* Sezione Cliente Finale */}
                {isCustomer && (
                    <div className="border border-slate-200 bg-white rounded-xl p-5 flex flex-col justify-between shadow-sm">
                        <div>
                            <div className="flex items-center gap-2 mb-2 text-slate-800">
                                <Calendar className="w-6 h-6 text-violet-600" />
                                <h2 className="font-semibold text-lg">I Miei Saloni & Prenotazioni</h2>
                            </div>
                            <p className="text-sm text-slate-600">
                                Visualizza i saloni a cui sei affiliato e prenota nuovi trattamenti.
                            </p>
                        </div>
                        <Link
                            href="/dashboard/customer"
                            className="mt-6 inline-block text-center text-sm font-medium bg-slate-900 text-white py-2 px-4 rounded-lg hover:bg-slate-800 transition-colors"
                        >
                            Visualizza Saloni Affiliati
                        </Link>
                    </div>
                )}
            </div>
        </div>
    );
}