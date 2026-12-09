import { ReactNode } from 'react';
import { ActivityIndicator, KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, TextInputProps, View, ViewStyle } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

export const colors = {
    primary: '#7c3aed',
    primaryDark: '#6d28d9',
    text: '#0f172a',
    muted: '#64748b',
    border: '#e2e8f0',
    bg: '#f8fafc',
    card: '#ffffff',
    danger: '#dc2626',
    dangerBg: '#fef2f2',
    okBg: '#ecfdf5',
    ok: '#047857',
};

export function Screen({ children, scroll = true, padded = true }: { children: ReactNode; scroll?: boolean; padded?: boolean }) {
    const content = <View style={padded ? styles.padded : undefined}>{children}</View>;
    return (
        <SafeAreaView style={styles.screen} edges={['top', 'left', 'right']}>
            <KeyboardAvoidingView style={{ flex: 1 }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
                {scroll ? <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={{ paddingBottom: 32 }}>{content}</ScrollView> : content}
            </KeyboardAvoidingView>
        </SafeAreaView>
    );
}

export function Title({ children }: { children: ReactNode }) {
    return <Text style={styles.title} accessibilityRole="header">{children}</Text>;
}

export function Subtitle({ children }: { children: ReactNode }) {
    return <Text style={styles.subtitle}>{children}</Text>;
}

export function Card({ children, style }: { children: ReactNode; style?: ViewStyle }) {
    return <View style={[styles.card, style]}>{children}</View>;
}

export function Button({
    title, onPress, variant = 'primary', loading, disabled, accessibilityLabel,
}: {
    title: string; onPress: () => void; variant?: 'primary' | 'secondary' | 'danger'; loading?: boolean; disabled?: boolean; accessibilityLabel?: string;
}) {
    const off = disabled || loading;
    const bg = variant === 'primary' ? colors.primary : variant === 'danger' ? colors.dangerBg : colors.card;
    const fg = variant === 'primary' ? '#fff' : variant === 'danger' ? colors.danger : colors.text;
    return (
        <Pressable
            accessibilityRole="button"
            accessibilityLabel={accessibilityLabel ?? title}
            accessibilityState={{ disabled: !!off, busy: !!loading }}
            disabled={off}
            onPress={onPress}
            style={({ pressed }) => [styles.button, { backgroundColor: bg, opacity: off ? 0.55 : pressed ? 0.85 : 1, borderColor: variant === 'secondary' ? colors.border : bg }]}
        >
            {loading ? <ActivityIndicator color={fg} /> : <Text style={[styles.buttonText, { color: fg }]}>{title}</Text>}
        </Pressable>
    );
}

export function Notice({ kind, text }: { kind: 'error' | 'ok' | 'info'; text: string }) {
    const bg = kind === 'error' ? colors.dangerBg : kind === 'ok' ? colors.okBg : colors.card;
    const fg = kind === 'error' ? colors.danger : kind === 'ok' ? colors.ok : colors.muted;
    return (
        <View style={[styles.notice, { backgroundColor: bg, borderColor: fg + '55' }]} accessibilityRole={kind === 'error' ? 'alert' : undefined}>
            <Text style={{ color: fg, fontSize: 13 }}>{text}</Text>
        </View>
    );
}

export function TextField({ label, ...props }: { label: string } & TextInputProps) {
    return (
        <View style={{ marginBottom: 14 }}>
            <Text style={styles.label}>{label}</Text>
            <TextInput accessibilityLabel={label} placeholderTextColor="#94a3b8" style={styles.input} {...props} />
        </View>
    );
}

export function Chip({ label, selected, onPress, disabled }: { label: string; selected?: boolean; onPress: () => void; disabled?: boolean }) {
    return (
        <Pressable
            accessibilityRole="button"
            accessibilityState={{ selected: !!selected, disabled: !!disabled }}
            disabled={disabled}
            onPress={onPress}
            style={[styles.chip, selected && { backgroundColor: colors.primary, borderColor: colors.primary }, disabled && { opacity: 0.5 }]}
        >
            <Text style={{ color: selected ? '#fff' : colors.text, fontSize: 14, fontWeight: '500' }}>{label}</Text>
        </Pressable>
    );
}

export function Loading() {
    return <View style={{ padding: 32 }}><ActivityIndicator color={colors.primary} /></View>;
}

export function Empty({ text }: { text: string }) {
    return <Text style={{ color: colors.muted, fontSize: 14, paddingVertical: 12 }}>{text}</Text>;
}

export function SectionTitle({ children }: { children: ReactNode }) {
    return <Text style={styles.section}>{children}</Text>;
}

const styles = StyleSheet.create({
    screen: { flex: 1, backgroundColor: colors.bg },
    padded: { padding: 20 },
    title: { fontSize: 26, fontWeight: '700', color: colors.text },
    subtitle: { fontSize: 14, color: colors.muted, marginTop: 4, marginBottom: 16 },
    section: { fontSize: 13, fontWeight: '700', color: colors.muted, textTransform: 'uppercase', letterSpacing: 0.6, marginTop: 22, marginBottom: 8 },
    card: { backgroundColor: colors.card, borderRadius: 14, borderWidth: 1, borderColor: colors.border, padding: 16, marginBottom: 12 },
    button: { minHeight: 48, borderRadius: 12, borderWidth: 1, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 16, marginVertical: 4 },
    buttonText: { fontSize: 16, fontWeight: '600' },
    notice: { borderWidth: 1, borderRadius: 10, padding: 12, marginBottom: 12 },
    label: { fontSize: 13, fontWeight: '600', color: colors.muted, marginBottom: 6 },
    input: { minHeight: 48, borderWidth: 1, borderColor: colors.border, borderRadius: 12, paddingHorizontal: 14, fontSize: 16, color: colors.text, backgroundColor: colors.card },
    chip: { minHeight: 44, paddingHorizontal: 16, borderRadius: 22, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.card, alignItems: 'center', justifyContent: 'center', marginRight: 8, marginBottom: 8 },
});
