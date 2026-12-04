import Link from 'next/link';
import { auth, signOut } from '@/auth';
import { Sparkles, User, LogOut, LogIn } from 'lucide-react';

export default async function Navbar() {
    const session = await auth();

    return (
        <header className="bg-white border-b border-slate-200 sticky top-0 z-50">
            <div className="max-w-7xl mx-auto px-4 h-16 flex items-center justify-between">
                <Link href="/" className="flex items-center gap-2 font-bold text-lg text-slate-900">
                    <div className="w-8 h-8 rounded-lg bg-violet-600 flex items-center justify-center text-white">
                        <Sparkles className="w-4 h-4" />
                    </div>
                    BeautySalon
                </Link>

                <nav className="flex items-center gap-4">
                    <Link
                        href="/booking"
                        className="text-sm font-medium text-slate-600 hover:text-slate-900 transition-colors"
                    >
                        Prenota
                    </Link>

                    {session?.user ? (
                        <div className="flex items-center gap-3">
                            <Link
                                href="/dashboard"
                                className="text-sm font-medium text-violet-700 bg-violet-50 px-3 py-1.5 rounded-lg border border-violet-200 hover:bg-violet-100 transition-colors flex items-center gap-2"
                            >
                                <User className="w-4 h-4" />
                                <span>Dashboard ({session.user.role})</span>
                            </Link>

                            <form
                                action={async () => {
                                    'use server';
                                    await signOut({ redirectTo: '/' });
                                }}
                            >
                                <button
                                    type="submit"
                                    title="Disconnetti"
                                    className="p-2 text-slate-400 hover:text-rose-600 transition-colors rounded-lg hover:bg-slate-100"
                                >
                                    <LogOut className="w-4 h-4" />
                                </button>
                            </form>
                        </div>
                    ) : (
                        <Link
                            href="/login"
                            className="text-sm font-medium bg-slate-900 hover:bg-slate-800 text-white px-4 py-2 rounded-lg transition-colors flex items-center gap-2"
                        >
                            <LogIn className="w-4 h-4" /> Accedi
                        </Link>
                    )}
                </nav>
            </div>
        </header>
    );
}