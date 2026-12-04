import axios from "axios";
import { UserProfile } from "@/types/user";
import { CustomerSalon } from "@/types/salon";

// Se siamo lato server (Node.js nel container), usa INTERNAL_API_URL (http://backend:8080/api)
// Se siamo lato client (browser), usa NEXT_PUBLIC_API_URL (http://localhost:8085/api)
const API_BASE_URL = typeof window === "undefined"
  ? (process.env.INTERNAL_API_URL || process.env.NEXT_PUBLIC_API_URL || "http://backend:8080/api")
  : (process.env.NEXT_PUBLIC_API_URL || "http://localhost:8085/api");

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    "Content-Type": "application/json",
  },
});

export function setAuthToken(token?: string) {
  if (token) {
    apiClient.defaults.headers.common["Authorization"] = `Bearer ${token}`;
  } else {
    delete apiClient.defaults.headers.common["Authorization"];
  }
}

/**
 * Sincronizza o crea l'utente e il profilo Customer al login (server-side)
 */
export async function syncUserProfile(
  email: string,
  firstName: string,
  lastName: string
): Promise<UserProfile | null> {
  try {
    const secret = process.env.AUTH_SECRET || "dev-fallback-secret-key-at-least-32-chars-long!";
    const res = await fetch(`${API_BASE_URL}/users/sync`, {
      method: "POST",
      cache: "no-store",
      headers: {
        "Content-Type": "application/json",
        "X-Internal-Secret": secret,
      },
      body: JSON.stringify({ email, firstName, lastName }),
    });

    if (!res.ok) {
      throw new Error(`Errore sync profilo utente: ${res.statusText}`);
    }

    return await res.json();
  } catch (error) {
    console.error("Errore fetch syncUserProfile:", error);
    return null;
  }
}

/**
 * Recupera i saloni a cui il cliente autenticato è affiliato
 */
export async function getCustomerSalons(accessToken: string): Promise<CustomerSalon[]> {
  const res = await fetch(`${API_BASE_URL}/customers/me/salons`, {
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
