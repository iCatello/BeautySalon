namespace BeautySalon.Api.DTOs;

public record CreateServiceRequest(
    Guid SalonId,
    string Name,
    string? Description,
    decimal DefaultPrice,
    int DefaultDurationMinutes,
    int ProcessingTimeMinutes = 0,
    int BufferTimeMinutes = 0,
    string? Category = null,
    int SortOrder = 0
);

public record UpdateServiceRequest(
    string Name,
    string? Description,
    decimal DefaultPrice,
    int DefaultDurationMinutes,
    int ProcessingTimeMinutes,
    int BufferTimeMinutes,
    bool IsActive = true,
    string? Category = null,
    int SortOrder = 0
);

public record ServiceResponse(
    Guid Id,
    Guid SalonId,
    string Name,
    string? Description,
    decimal DefaultPrice,
    int DefaultDurationMinutes,
    int ProcessingTimeMinutes,
    int BufferTimeMinutes,
    bool IsActive = true,
    string? Category = null,
    int SortOrder = 0
);

public record AssignOperatorServiceRequest(
    Guid OperatorId,
    int? CustomDurationMinutes,
    decimal? CustomPrice
);

public record OperatorServiceResponse(
    Guid OperatorId,
    string OperatorFullName,
    Guid ServiceId,
    string ServiceName,
    int EffectiveDurationMinutes,
    decimal EffectivePrice,
    bool HasCustomOverride
);