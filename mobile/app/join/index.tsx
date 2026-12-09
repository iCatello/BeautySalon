import { useState } from 'react';
import { Linking, Text, View } from 'react-native';
import { CameraView, useCameraPermissions } from 'expo-camera';
import { useRouter } from 'expo-router';
import { parseJoinCode } from '@/lib/pending-join';
import { Button, Notice, Screen, SectionTitle, TextField, colors } from '@/ui';

export default function JoinScanScreen() {
    const router = useRouter();
    const [permission, requestPermission] = useCameraPermissions();
    const [scanned, setScanned] = useState(false);
    const [manual, setManual] = useState('');
    const [error, setError] = useState<string | null>(null);

    const go = (raw: string) => {
        const code = parseJoinCode(raw);
        if (!code) {
            setError('Codice non riconosciuto. Controlla di aver inquadrato il QR del salone.');
            return false;
        }
        setError(null);
        router.replace(`/join/${code}`);
        return true;
    };

    return (
        <Screen>
            <Text style={{ color: colors.muted, marginBottom: 16 }}>Inquadra il QR code che trovi in salone per aggiungerlo ai tuoi saloni.</Text>

            {permission?.granted ? (
                <View style={{ height: 300, borderRadius: 16, overflow: 'hidden', marginBottom: 12 }}>
                    <CameraView
                        style={{ flex: 1 }}
                        facing="back"
                        barcodeScannerSettings={{ barcodeTypes: ['qr'] }}
                        onBarcodeScanned={scanned ? undefined : ({ data }) => { setScanned(true); if (!go(data)) setTimeout(() => setScanned(false), 1500); }}
                    />
                </View>
            ) : permission && !permission.canAskAgain ? (
                <>
                    <Notice kind="info" text="Il permesso della fotocamera è disattivato. Puoi attivarlo dalle impostazioni oppure inserire il codice a mano qui sotto." />
                    <Button title="Apri impostazioni" variant="secondary" onPress={() => void Linking.openSettings()} />
                </>
            ) : (
                <Button title="Consenti l'uso della fotocamera" onPress={() => void requestPermission()} />
            )}

            {error && <Notice kind="error" text={error} />}

            <SectionTitle>Oppure inserisci il codice</SectionTitle>
            <TextField label="Codice del salone" value={manual} onChangeText={setManual} autoCapitalize="none" autoCorrect={false} placeholder="Es. a1b2c3d4e5f6" />
            <Button title="Continua" disabled={!manual.trim()} onPress={() => go(manual)} />
        </Screen>
    );
}
