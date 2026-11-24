namespace BeautySalon.Api.DTOs;

using BeautySalon.Domain.Common.Enums;
using BeautySalon.Domain.Enums;

public record CreateOperatorRequest(
    Guid SalonId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    OperatorRole Role
);

public record UpdateOperatorRequest(
    string FirstName,
    string LastName,
    string? PhoneNumber,
    OperatorRole Role,
    bool IsActive
);

public record WorkingScheduleDto(
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    TimeOnly? BreakStartTime,
    TimeOnly? BreakEndTime
);

public record SetWorkingSchedulesRequest(
    List<WorkingScheduleDto> Schedules
);

public record CreateAbsenceRequest(
    DateTime StartUtc,
    DateTime EndUtc,
    AbsenceReason Reason,
    string? Notes
);

public record OperatorResponse(
    Guid Id,
    Guid SalonId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Role,
    bool IsActive
);