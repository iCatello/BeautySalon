import './globals.css';
import Providers from './providers';
import Navbar from '@/components/Navbar';
import { auth } from '@/auth';

export const metadata = {
    title: 'Beauty Salon Management',
    description: 'Prenotazioni e Backoffice per Saloni di Bellezza',
};

export default async function RootLayout({ children }: { children: React.ReactNode }) {
    const session = await auth();

    return (
        <html lang="it">
            <body className="bg-slate-50 text-slate-900 antialiased min-h-screen flex flex-col">
                <Navbar />
                <main className="flex-1">
                    <Providers session={session}>{children}</Providers>
                </main>
            </body>
        </html>
    );
}