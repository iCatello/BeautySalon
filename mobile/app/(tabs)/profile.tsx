import { useState } from 'react';
import { Alert, Text, View } from 'react-native';
import Constants from 'expo-constants';
import { useMutation } from '@tanstack/react-query';
import { api } from '@/lib/api';
import { errorMessage, useSession } from '@/lib/session';
import { Profile } from '@/types';
import { Button, Notice, Screen, SectionTitle, TextField, Title, colors } from '@/ui';

export default function ProfileScreen() {
    const { user, signOut, deleteAccount, updateUser } = useSession();
    const [firstName, setFirstName] = useState(user?.firstName ?? '');
    const [lastName, setLastName] = useState(user?.lastName ?? '');
    const [phone, setPhone] = useState(user?.phoneNumber ?? '');
    const [message, setMessage] = useState<{ kind: 'ok' | 'error'; text: string } | null>(null);

    const save = useMutation({
        mutationFn: () => api('/users/me', { method: 'PUT', body: { firstName: firstName.trim(), lastName: lastName.trim(), phoneNumber: phone.trim() || null } }),
        onSuccess: () => {
            if (user) updateUser({ ...user, firstName: firstName.trim(), lastName: lastName.trim(), phoneNumber: phone.trim() || null } as Profile);
            setMessage({ kind: 'ok', text: 'Profilo salvato.' });
        },
        onError: (e) => setMessage({ kind: 'error', text: errorMessage(e) }),
    });

    const remove = useMutation({
        mutationFn: () => deleteAccount(),
        onError: (e) => setMessage({ kind: 'error', text: errorMessage(e, 'Eliminazione non riuscita. Riprova.') }),
    });

    // Doppia conferma: l'operazione è irreversibile (richiesta anche da App Store e Google Play)
    const confirmDelete = () =>
        Alert.alert(
            'Eliminare il tuo account?',
            'Le prenotazioni future verranno annullate e i tuoi dati personali cancellati. L\'operazione non si può annullare.',
            [
                { text: 'Annulla', style: 'cancel' },
                {
                    text: 'Continua', style: 'destructive',
                    onPress: () => Alert.alert('Sei sicuro?', 'Questa è l\'ultima conferma.', [
                        { text: 'No, mantieni', style: 'cancel' },
                        { text: 'Elimina definitivamente', style: 'destructive', onPress: () => { setMessage(null); remove.mutate(); } },
                    ]),
                },
            ]
        );

    return (
        <Screen>
            <Title>Profilo</Title>
            <Text style={{ color: colors.muted, marginTop: 4, marginBottom: 16 }}>{user?.email}</Text>

            {message && <Notice kind={message.kind} text={message.text} />}

            <TextField label="Nome" value={firstName} onChangeText={setFirstName} autoComplete="given-name" textContentType="givenName" />
            <TextField label="Cognome" value={lastName} onChangeText={setLastName} autoComplete="family-name" textContentType="familyName" />
            <TextField label="Telefono" value={phone} onChangeText={setPhone} keyboardType="phone-pad" autoComplete="tel" textContentType="telephoneNumber" placeholder="Per essere contattato dal salone" />
            <Button title="Salva" loading={save.isPending} disabled={!firstName.trim() || !lastName.trim()} onPress={() => { setMessage(null); save.mutate(); }} />

            <SectionTitle>Account</SectionTitle>
            <Button title="Esci" variant="secondary" onPress={() => void signOut()} />
            <View style={{ height: 8 }} />
            <Button title="Elimina il mio account" variant="danger" loading={remove.isPending} onPress={confirmDelete} />

            <Text style={{ color: colors.muted, fontSize: 12, textAlign: 'center', marginTop: 28 }}>
                BeautySalon {Constants.expoConfig?.version ?? ''}
            </Text>
        </Screen>
    );
}
