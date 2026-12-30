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
    isActive?: boolean;
    category?: string | null;
    sortOrder?: number;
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

// ---- Backoffice salone ----
export interface SalonDetail {
    id: string;
    name: string;
    address: string;
    city: string;
    phoneNumber?: string | null;
    email?: string | null;
    description?: string | null;
    timeZoneId: string;
    isActive: boolean;
    /** Visibile solo a chi gestisce il salone. */
    joinCode?: string | null;
    minAdvanceMinutes: number;
    maxAdvanceDays: number;
    freeCancellationHours: number;
    slotIntervalMinutes: number;
}

export interface StaffCustomer {
    id: string;
    firstName: string;
    lastName: string;
    email?: string | null;
    phoneNumber?: string | null;
    hasAccount: boolean;
    notes?: string | null;
    joinedAtUtc?: string | null;
    appointmentsCount: number;
}

export interface OpeningHourRow {
    id?: string;
    dayOfWeek: number;
    openTime: string;
    closeTime: string;
    breakStartTime?: string | null;
    breakEndTime?: string | null;
}

export interface ClosureRow {
    id: string;
    startDate: string;
    endDate: string;
    reason?: string | null;
    isRecurringYearly: boolean;
}

export interface ScheduleRow {
    dayOfWeek: number;
    startTime: string;
    endTime: string;
    breakStartTime?: string | null;
    breakEndTime?: string | null;
}

export interface AbsenceRow {
    id: string;
    operatorId: string;
    startUtc: string;
    endUtc: string;
    reason: number;
    notes?: string | null;
}

export interface OperatorServiceLink {
    operatorId: string;
    operatorFullName: string;
    serviceId: string;
    effectiveDurationMinutes: number;
    effectivePrice: number;
    hasCustomOverride: boolean;
}

export const DAY_NAMES = ['Domenica', 'Lunedì', 'Martedì', 'Mercoledì', 'Giovedì', 'Venerdì', 'Sabato'] as const;
export const ABSENCE_REASONS = ['Ferie', 'Malattia', 'Permesso', 'Altro'] as const;
export const OPERATOR_ROLES = ['Staff', 'Senior', 'Receptionist', 'Manager'] as const;

// ---- Area Admin globale ----
export interface AdminSalon {
    id: string;
    name: string;
    address: string;
    city: string;
    phoneNumber?: string | null;
    email?: string | null;
    isActive: boolean;
    timeZoneId?: string;
    operatorsCount: number;
    servicesCount: number;
    customersCount: number;
    managers: { userId: string; email: string; firstName: string; lastName: string; isActive: boolean }[];
}

export interface AdminUserRole {
    id: string;
    roleName: string;
    salonId?: string | null;
}

export interface AdminUser {
    id: string;
    email: string;
    firstName: string;
    lastName: string;
    isActive: boolean;
    roles: AdminUserRole[];
}
