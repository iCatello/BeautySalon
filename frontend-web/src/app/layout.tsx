import './globals.css';
import Providers from './providers';
import Navbar from '@/components/Navbar';

export const metadata = {
    title: 'Beauty Salon Management',
    description: 'Prenotazioni e Backoffice per Saloni di Bellezza',
};

export default function RootLayout({ children }: { children: React.ReactNode }) {
    return (
        <html lang="it">
            <body className="bg-slate-50 text-slate-900 antialiased min-h-screen flex flex-col">
                <Navbar />
                <main className="flex-1">
                    <Providers>{children}</Providers>
                </main>
            </body>
        </html>
    );
}