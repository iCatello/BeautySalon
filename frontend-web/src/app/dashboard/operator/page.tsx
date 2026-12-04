import { auth } from "@/auth";
import { redirect } from "next/navigation";
import { hasRole, isSystemAdmin } from "@/lib/auth-utils";
import { Calendar } from "lucide-react";

export default async function OperatorDashboardPage() {
    const session = await auth();
    if (!session?.user) redirect("/login");

    const roles = session.user.roles || [];
    if (!hasRole(roles, "Operator") && !hasRole(roles, "SalonAdmin") && !isSystemAdmin(roles)) {
        redirect("/dashboard");
    }

    return (
        <div className="max-w-5xl mx-auto p-6">
            <h1 className="text-2xl font-bold text-slate-900 mb-2">Agenda Operatore</h1>
            <p className="text-sm text-slate-500 mb-6">Visualizza e gestisci i tuoi appuntamenti giornalieri e settimanali.</p>
            <div className="bg-white border border-slate-200 rounded-xl p-6 flex items-center gap-3 text-slate-600 text-sm">
                <Calendar className="w-5 h-5 text-violet-600" />
                <span>Agenda collegata alle API `/api/appointments`.</span>
            </div>
        </div>
    );
}
