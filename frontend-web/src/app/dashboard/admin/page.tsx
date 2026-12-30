import { auth } from "@/auth";
import { redirect } from "next/navigation";
import { isSystemAdmin } from "@/lib/auth-utils";
import { ShieldCheck } from "lucide-react";
import AdminPanel from "@/components/admin/AdminPanel";

export default async function AdminDashboardPage() {
    const session = await auth();
    if (!session?.user) redirect("/login");

    if (!isSystemAdmin(session.user.roles || [])) {
        redirect("/dashboard");
    }

    return (
        <div className="max-w-6xl mx-auto p-6">
            <div className="flex items-center gap-2 mb-2 text-red-700">
                <ShieldCheck className="w-6 h-6" />
                <h1 className="text-2xl font-bold text-slate-900">Amministrazione Globale</h1>
            </div>
            <p className="text-sm text-slate-500 mb-6">
                Gestione globale di tutti i saloni, utenti e ruoli di sistema.
            </p>

            <AdminPanel />
        </div>
    );
}
