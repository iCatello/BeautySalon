'use client';

import { signIn } from 'next-auth/react';
import { Sparkles } from 'lucide-react';

export default function LoginPage() {
    return (
        <div className="min-h-screen flex items-center justify-center bg-slate-50">
            <div className="bg-white p-8 rounded-xl shadow-sm border border-slate-200 w-full max-w-sm text-center">
                <div className="w-12 h-12 bg-violet-600 text-white rounded-xl flex items-center justify-center mx-auto mb-4">
                    <Sparkles className="w-6 h-6" />
                </div>
                <h1 className="text-xl font-bold text-slate-900 mb-2">Accedi a BeautySalon</h1>
                <p className="text-xs text-slate-500 mb-6">Gestione appuntamenti e backoffice saloni</p>

                <button
                    type="button"
                    onClick={() => signIn('google', { callbackUrl: '/dashboard' })}
                    className="w-full bg-slate-900 hover:bg-slate-800 text-white font-medium py-2.5 rounded-lg transition-colors text-sm"
                >
                    Continua con Google
                </button>
            </div>
        </div>
    );
}