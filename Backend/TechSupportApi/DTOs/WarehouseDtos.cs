namespace TechSupportApi.DTOs;

public sealed record LocationMasterDto(
    long LocationId, string LocationCode, string? ZoneCode, int? AisleNo, int? LevelNo, DateTime? CreatedDate);

public sealed record LoadTypeDto(int LoadTypeId, string LoadTypeName);

public sealed record ShuttleMasterDto(
    long ShuttleId, string ShuttleCode, string? FirmwareVersion, int? BatteryHealth,
    DateOnly? LastMaintenanceDate, int? TotalOperationalHours, bool? ActiveFlag, DateTime? CreatedDate);

public sealed record ErrorCodeDto(string ErrorCode, string ErrorDescription, string? Severity, DateTime? CreatedDate);

public sealed record ShuttleTelemetryDto(
    long TelemetryId,
    long ShuttleId,
    long LocationId,
    decimal? TemperatureC,
    string? MotorStatus,
    string? AlarmStatus,
    int? BatteryLevel,
    int? LoadTypeId,
    decimal? LoadWeightKg,
    decimal? ShuttleSpeed,
    string? ShuttleDirection,
    decimal? MotorTemperatureC,
    string? DoorStatus,
    bool? EmergencyStopActivated,
    DateTime LastPositionUpdate,
    string? CommunicationStatus,
    int? CommunicationSignalStrength,
    string? OperatingMode,
    int? HoursSinceLastMaintenance,
    decimal? TemperatureWarningLevel,
    string? ShuttleStatus,
    string? ErrorCode,
    DateTime? CreatedDate);

public sealed record ShuttleEventDto(
    long EventId, long ShuttleId, string? ErrorCode, DateTime EventTimestamp,
    string? EventDescription, bool? ResolvedFlag, DateTime? ResolvedTimestamp, DateTime? CreatedDate);

public sealed record KnowledgeDocumentDto(
    long DocumentId, string DocumentName, string? DocumentType, string? UploadedBy, DateTime? UploadedDate);

public sealed record DocumentChunkDto(
    long ChunkId, long DocumentId, string ChunkText, float[]? Embedding, DateTime? CreatedDate);

public sealed record CurrentShuttleStatusDto(
    string ShuttleCode, string LocationCode, decimal? TemperatureC, string? MotorStatus,
    string? AlarmStatus, int? BatteryLevel, decimal? ShuttleSpeed, string? ShuttleDirection,
    string? ShuttleStatus, string? CommunicationStatus, DateTime LastPositionUpdate);
