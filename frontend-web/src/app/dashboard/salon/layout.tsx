import { auth } from "@/auth";
import { redirect } from "next/navigation";
import { hasRole, isSystemAdmin } from "@/lib/auth-utils";
import SalonShell from "@/components/salon/SalonShell";

// Controllo ruolo lato server per tutte le pagine del backoffice (oltre a proxy.ts e alle regole del backend).
export default async function SalonLayout({ children }: { children: React.ReactNode }) {
    const session = await auth();
    if (!session?.user) redirect("/login");

    const roles = session.user.roles || [];
    if (!hasRole(roles, "SalonAdmin") && !isSystemAdmin(roles)) {
        redirect("/dashboard");
    }

    return <SalonShell>{children}</SalonShell>;
}
