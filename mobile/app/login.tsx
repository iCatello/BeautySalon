import { useEffect, useState } from 'react';
import { Platform, Text, View } from 'react-native';
import * as AppleAuthentication from 'expo-apple-authentication';
import * as Google from 'expo-auth-session/providers/google';
import * as WebBrowser from 'expo-web-browser';
import { GOOGLE, googleConfigured } from '@/config';
import { errorMessage, useSession } from '@/lib/session';
import { Button, Notice, Screen, colors } from '@/ui';

WebBrowser.maybeCompleteAuthSession();

// Il componente esiste solo se Google è configurato: l'hook di expo-auth-session lancia un errore senza client ID
function GoogleButton({ onToken, onError, busy }: { onToken: (idToken: string) => void; onError: (m: string) => void; busy: boolean }) {
    const [request, response, promptAsync] = Google.useIdTokenAuthRequest(GOOGLE);

    useEffect(() => {
        if (!response) return;
        if (response.type === 'success') {
            const idToken = response.params?.id_token ?? response.authentication?.idToken;
            if (idToken) onToken(idToken);
            else onError('Google non ha restituito un token valido. Riprova.');
        } else if (response.type === 'error') {
            onError('Accesso con Google non riuscito. Riprova.');
        }
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [response]);

    return <Button title="Continua con Google" loading={busy} disabled={!request} onPress={() => void promptAsync()} />;
}

export default function LoginScreen() {
    const { signIn } = useSession();
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState<string | null>(null);
    const [appleOk, setAppleOk] = useState(false);

    useEffect(() => {
        if (Platform.OS === 'ios') AppleAuthentication.isAvailableAsync().then(setAppleOk).catch(() => setAppleOk(false));
    }, []);

    const run = async (provider: 'google' | 'apple', idToken: string, first?: string | null, last?: string | null) => {
        setBusy(true);
        setError(null);
        try {
            await signIn(provider, idToken, first, last);
        } catch (e) {
            setError(errorMessage(e, 'Accesso non riuscito. Riprova.'));
        } finally {
            setBusy(false);
        }
    };

    const apple = async () => {
        try {
            const cred = await AppleAuthentication.signInAsync({
                requestedScopes: [AppleAuthentication.AppleAuthenticationScope.FULL_NAME, AppleAuthentication.AppleAuthenticationScope.EMAIL],
            });
            if (!cred.identityToken) return setError('Apple non ha restituito un token valido. Riprova.');
            // Apple fornisce il nome solo al PRIMO accesso e fuori dal token: lo inoltriamo al server
            await run('apple', cred.identityToken, cred.fullName?.givenName, cred.fullName?.familyName);
        } catch (e) {
            if ((e as { code?: string }).code !== 'ERR_REQUEST_CANCELED') setError('Accesso con Apple non riuscito. Riprova.');
        }
    };

    return (
        <Screen scroll={false}>
            <View style={{ flex: 1, justifyContent: 'center', minHeight: 520 }}>
                <Text style={{ fontSize: 34, fontWeight: '800', color: colors.primary }}>BeautySalon</Text>
                <Text style={{ fontSize: 16, color: colors.muted, marginTop: 8, marginBottom: 36 }}>
                    Prenota i tuoi appuntamenti in pochi tocchi.
                </Text>

                {error && <Notice kind="error" text={error} />}

                {googleConfigured ? (
                    <GoogleButton busy={busy} onToken={(t) => run('google', t)} onError={setError} />
                ) : (
                    <Notice kind="info" text="Accesso con Google non configurato in questa versione dell'app." />
                )}

                {appleOk && (
                    <View style={{ marginTop: 8 }}>
                        <AppleAuthentication.AppleAuthenticationButton
                            buttonType={AppleAuthentication.AppleAuthenticationButtonType.CONTINUE}
                            buttonStyle={AppleAuthentication.AppleAuthenticationButtonStyle.BLACK}
                            cornerRadius={12}
                            style={{ height: 48 }}
                            onPress={() => void apple()}
                        />
                    </View>
                )}

                <Text style={{ fontSize: 12, color: colors.muted, marginTop: 24, textAlign: 'center' }}>
                    Accedendo accetti che i tuoi dati (nome, email, telefono, prenotazioni) siano condivisi con i saloni che scegli.
                    Puoi eliminare il tuo account in qualsiasi momento dal Profilo.
                </Text>
            </View>
        </Screen>
    );
}
