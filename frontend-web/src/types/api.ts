export interface Salon {
    id: string;
    name: string;
    address: string;
    city: string;
    phoneNumber?: string;
    timeZoneId?: string;
}

export interface Service {
    id: string;
    salonId: string;
    name: string;
    description?: string;
    defaultPrice: number;
    defaultDurationMinutes: number;
    processingTimeMinutes?: number;
    bufferTimeMinutes?: number;
}

export interface Operator {
    id: string;
    salonId: string;
    firstName: string;
    lastName: string;
    email: string;
    phoneNumber?: string;
    role: string;
    isActive: boolean;
}

export interface AvailableSlot {
    operatorId: string;
    operatorName?: string;
    startUtc: string;
    endUtc: string;
    totalDurationMinutes?: number;
    totalPrice: number;
}

export interface AppointmentItem {
    id: string;
    serviceId: string;
    serviceName: string;
    operatorId: string;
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
    customerId: string;
    customerName: string;
    customerPhone?: string | null;
    status: number;
    totalPrice: number;
    depositAmount: number;
    cancellationReason?: string | null;
    cancelledAtUtc?: string | null;
    items: AppointmentItem[];
}
