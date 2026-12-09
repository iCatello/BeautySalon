export interface Role { roleName: string; salonId?: string | null }

export interface Profile {
    id: string;
    email: string;
    firstName: string;
    lastName: string;
    phoneNumber?: string | null;
    isActive: boolean;
    roles: Role[];
}

export interface Salon {
    id: string;
    name: string;
    address: string;
    city: string;
    phoneNumber?: string | null;
    timeZoneId?: string;
}

export interface SalonDetail extends Salon {
    maxAdvanceDays: number;
    minAdvanceMinutes: number;
    freeCancellationHours: number;
    description?: string | null;
}

export interface MySalon {
    salonId: string;
    name: string;
    address: string;
    city: string;
    phoneNumber?: string | null;
}

export interface Service {
    id: string;
    name: string;
    description?: string | null;
    defaultPrice: number;
    defaultDurationMinutes: number;
    category?: string | null;
    isActive?: boolean;
}

export interface Slot {
    operatorId: string;
    operatorName: string;
    startUtc: string;
    endUtc: string;
    totalDurationMinutes: number;
    totalPrice: number;
}

export interface AppointmentItem {
    id: string;
    serviceName: string;
    operatorName: string;
    startUtc: string;
    endUtc: string;
    appliedPrice: number;
}

/** Valori numerici dell'enum AppointmentStatus del backend. */
export const AppointmentStatus = { Draft: 0, Confirmed: 1, Completed: 2, Cancelled: 3, NoShow: 4 } as const;

export interface Appointment {
    id: string;
    salonId: string;
    status: number;
    totalPrice: number;
    cancellationReason?: string | null;
    items: AppointmentItem[];
}
