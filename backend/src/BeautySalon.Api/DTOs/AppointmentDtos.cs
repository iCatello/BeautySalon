namespace BeautySalon.Api.DTOs;

using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;

// DTO Disponibilità
public record AvailabilityQuery(
    Guid SalonId,
    DateOnly Date,
    List<Guid> ServiceIds,
    Guid? OperatorId = null
);

public record AvailableSlotDto(
    Guid OperatorId,
    string OperatorName,
    DateTime StartUtc,
    DateTime EndUtc,
    int TotalDurationMinutes,
    decimal TotalPrice
);

// DTO Prenotazioni
public record ServiceBookingItem(
    Guid ServiceId,
    Guid? OperatorId
);

public record CreateAppointmentRequest(
    Guid SalonId,
    Guid CustomerId,
    DateTime StartUtc,
    List<ServiceBookingItem> Items,
    decimal DepositAmount = 0m
);

public record UpdateAppointmentStatusRequest(
    AppointmentStatus Status,
    string? Reason = null
);

public record AppointmentItemResponse(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    Guid OperatorId,
    string OperatorName,
    DateTime StartUtc,
    DateTime EndUtc,
    decimal AppliedPrice
);

public record AppointmentResponse(
    Guid Id,
    Guid SalonId,
    Guid CustomerId,
    string CustomerFullName,
    string CustomerPhoneNumber,
    AppointmentStatus Status,
    decimal TotalPrice,
    decimal DepositAmount,
    string? CancellationReason,
    DateTime? CancelledAtUtc,
    List<AppointmentItemResponse> Items
);