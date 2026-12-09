import axios from "axios";
import { UserProfile } from "@/types/user";
import { CustomerSalon } from "@/types/salon";

// Se siamo lato server (Node.js nel container), usa INTERNAL_API_URL (http://backend:8080/api)
// Se siamo lato client (browser), usa NEXT_PUBLIC_API_URL (http://localhost:8085/api)
const SERVER_API_URL = process.env.INTERNAL_API_URL || process.env.NEXT_PUBLIC_API_URL || "http://backend:8080/api";
const API_BASE_URL =
  typeof window === "undefined"
    ? SERVER_API_URL
    : process.env.NEXT_PUBLIC_API_URL || "http://localhost:8085/api";

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
});

// Token dell'utente corrente. Esiste SOLO nel browser: sul server questo modulo e' condiviso
// tra tutte le richieste, quindi un token qui finirebbe a utenti diversi.
let browserAccessToken: string | undefined;

export function setAuthToken(token?: string) {
  if (typeof window === "undefined") return;
  browserAccessToken = token || undefined;
}

apiClient.interceptors.request.use((config) => {
  if (browserAccessToken) {
    config.headers.Authorization = `Bearer ${browserAccessToken}`;
  }
  return config;
});

/**
 * Crea (al primo accesso) o legge l'utente e il profilo Customer dopo il login (solo server-side).
 * L'identita' e' quella del token firmato: l'email non viene piu' inviata nel body.
 */
export async function syncUserProfile(
  accessToken: string,
  firstName: string,
  lastName: string
): Promise<UserProfile | null> {
  try {
    const res = await fetch(`${SERVER_API_URL}/users/sync`, {
      method: "POST",
      cache: "no-store",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${accessToken}`,
      },
      body: JSON.stringify({ firstName, lastName }),
    });

    if (!res.ok) {
      throw new Error(`Errore sync profilo utente: ${res.status} ${res.statusText}`);
    }

    return await res.json();
  } catch (error) {
    console.error("Errore fetch syncUserProfile:", error);
    return null;
  }
}

/**
 * Recupera i saloni a cui il cliente autenticato e' affiliato (solo server-side)
 */
export async function getCustomerSalons(accessToken: string): Promise<CustomerSalon[]> {
  const res = await fetch(`${SERVER_API_URL}/customers/me/salons`, {
    cache: "no-store",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${accessToken}`,
    },
  });

  if (!res.ok) {
    throw new Error(`Errore durante il recupero dei saloni: ${res.statusText}`);
  }

  return res.json();
}
