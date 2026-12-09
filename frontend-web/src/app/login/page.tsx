'use client';

import { Suspense } from 'react';
import { useSearchParams } from 'next/navigation';
import { signIn } from 'next-auth/react';
import { Sparkles } from 'lucide-react';

function LoginContent() {
    const params = useSearchParams();
    // NextAuth accetta solo callbackUrl dello stesso sito. Es.: /join/<codice> dopo la scansione del QR.
    const callbackUrl = params.get('callbackUrl') || '/dashboard';
    const error = params.get('error');

    const errorMessage =
        error === 'blocked'
            ? 'Il tuo account e\' stato disattivato. Contatta il salone o l\'amministratore.'
            : error
              ? 'Accesso non riuscito. Riprova.'
              : null;

    return (
        <div className="min-h-screen flex items-center justify-center bg-slate-50">
            <div className="bg-white p-8 rounded-xl shadow-sm border border-slate-200 w-full max-w-sm text-center">
                <div className="w-12 h-12 bg-violet-600 text-white rounded-xl flex items-center justify-center mx-auto mb-4">
                    <Sparkles className="w-6 h-6" />
                </div>
                <h1 className="text-xl font-bold text-slate-900 mb-2">Accedi a BeautySalon</h1>
                <p className="text-xs text-slate-500 mb-6">Gestione appuntamenti e backoffice saloni</p>

                {errorMessage && (
                    <p role="alert" className="text-xs text-red-700 bg-red-50 border border-red-200 rounded-lg p-2 mb-4">
                        {errorMessage}
                    </p>
                )}

                <button
                    type="button"
                    onClick={() => signIn('google', { callbackUrl })}
                    className="w-full bg-slate-900 hover:bg-slate-800 text-white font-medium py-2.5 rounded-lg transition-colors text-sm"
                >
                    Continua con Google
                </button>
            </div>
        </div>
    );
}

export default function LoginPage() {
    return (
        <Suspense fallback={null}>
            <LoginContent />
        </Suspense>
    );
}
