using TechSupportApi.Entities;

namespace TechSupportApi.DTOs;

public static class WarehouseDtoMappings
{
    public static LocationMasterDto ToDto(this LocationMaster entity) =>
        new(entity.LocationId, entity.LocationCode, entity.ZoneCode, entity.AisleNo, entity.LevelNo, entity.CreatedDate);

    public static LoadTypeDto ToDto(this LoadType entity) => new(entity.LoadTypeId, entity.LoadTypeName);

    public static ShuttleMasterDto ToDto(this ShuttleMaster entity) =>
        new(entity.ShuttleId, entity.ShuttleCode, entity.FirmwareVersion, entity.BatteryHealth,
            entity.LastMaintenanceDate, entity.TotalOperationalHours, entity.ActiveFlag, entity.CreatedDate);

    public static ErrorCodeDto ToDto(this ErrorCode entity) =>
        new(entity.Code, entity.ErrorDescription, entity.Severity, entity.CreatedDate);

    public static ShuttleTelemetryDto ToDto(this ShuttleTelemetry entity) =>
        new(entity.TelemetryId, entity.ShuttleId, entity.LocationId, entity.TemperatureC,
            entity.MotorStatus, entity.AlarmStatus, entity.BatteryLevel, entity.LoadTypeId,
            entity.LoadWeightKg, entity.ShuttleSpeed, entity.ShuttleDirection, entity.MotorTemperatureC,
            entity.DoorStatus, entity.EmergencyStopActivated, entity.LastPositionUpdate,
            entity.CommunicationStatus, entity.CommunicationSignalStrength, entity.OperatingMode,
            entity.HoursSinceLastMaintenance, entity.TemperatureWarningLevel, entity.ShuttleStatus,
            entity.ErrorCode, entity.CreatedDate);

    public static ShuttleEventDto ToDto(this ShuttleEvent entity) =>
        new(entity.EventId, entity.ShuttleId, entity.ErrorCode, entity.EventTimestamp,
            entity.EventDescription, entity.ResolvedFlag, entity.ResolvedTimestamp, entity.CreatedDate);

    public static KnowledgeDocumentDto ToDto(this KnowledgeDocument entity) =>
        new(entity.DocumentId, entity.DocumentName, entity.DocumentType, entity.UploadedBy, entity.UploadedDate);

    public static DocumentChunkDto ToDto(this DocumentChunk entity) =>
        new(entity.ChunkId, entity.DocumentId, entity.ChunkText, entity.Embedding?.ToArray(), entity.CreatedDate);

    public static CurrentShuttleStatusDto ToDto(this CurrentShuttleStatus entity) =>
        new(entity.ShuttleCode, entity.LocationCode, entity.TemperatureC, entity.MotorStatus,
            entity.AlarmStatus, entity.BatteryLevel, entity.ShuttleSpeed, entity.ShuttleDirection,
            entity.ShuttleStatus, entity.CommunicationStatus, entity.LastPositionUpdate);
}
