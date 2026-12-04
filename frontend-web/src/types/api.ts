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
