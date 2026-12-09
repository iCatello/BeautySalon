/** Configurazione pubblica dell'app (incorporata al build da EXPO_PUBLIC_*). */
export const API_URL = (process.env.EXPO_PUBLIC_API_URL ?? 'http://localhost:8085/api').replace(/\/$/, '');

export const GOOGLE = {
    webClientId: process.env.EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID || undefined,
    iosClientId: process.env.EXPO_PUBLIC_GOOGLE_IOS_CLIENT_ID || undefined,
    androidClientId: process.env.EXPO_PUBLIC_GOOGLE_ANDROID_CLIENT_ID || undefined,
};

export const googleConfigured = !!(GOOGLE.webClientId || GOOGLE.iosClientId || GOOGLE.androidClientId);
