using Microsoft.EntityFrameworkCore;
using TechSupportApi.Entities;

namespace TechSupportApi.Data;

public class WarehouseDbContext(DbContextOptions<WarehouseDbContext> options) : DbContext(options)
{
    public DbSet<LocationMaster> Locations => Set<LocationMaster>();
    public DbSet<LoadType> LoadTypes => Set<LoadType>();
    public virtual DbSet<ShuttleMaster> Shuttles => Set<ShuttleMaster>();
    public DbSet<ErrorCode> ErrorCodes => Set<ErrorCode>();
    public virtual DbSet<ShuttleTelemetry> Telemetry => Set<ShuttleTelemetry>();
    public DbSet<ShuttleEvent> Events => Set<ShuttleEvent>();
    public DbSet<KnowledgeDocument> KnowledgeDocuments => Set<KnowledgeDocument>();
    public DbSet<DocumentChunk> DocumentChunks => Set<DocumentChunk>();
    public virtual DbSet<CurrentShuttleStatus> CurrentShuttleStatuses => Set<CurrentShuttleStatus>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("wcs");
        modelBuilder.HasPostgresExtension("vector");
        modelBuilder.UseSerialColumns();

        ConfigureLocations(modelBuilder);
        ConfigureLoadTypes(modelBuilder);
        ConfigureShuttles(modelBuilder);
        ConfigureErrors(modelBuilder);
        ConfigureTelemetry(modelBuilder);
        ConfigureEvents(modelBuilder);
        ConfigureDocuments(modelBuilder);
        ConfigureCurrentStatus(modelBuilder);
    }

    private static void ConfigureLocations(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<LocationMaster>();
        entity.ToTable("location_master");
        entity.HasKey(x => x.LocationId).HasName("location_master_pkey");
        entity.Property(x => x.LocationId).HasColumnName("location_id");
        entity.Property(x => x.LocationCode).HasColumnName("location_code").HasMaxLength(50).IsRequired();
        entity.Property(x => x.ZoneCode).HasColumnName("zone_code").HasMaxLength(20);
        entity.Property(x => x.AisleNo).HasColumnName("aisle_no");
        entity.Property(x => x.LevelNo).HasColumnName("level_no");
        entity.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.HasIndex(x => x.LocationCode).IsUnique().HasDatabaseName("idx_location_code");
        entity.HasData(
            new LocationMaster { LocationId = 1, LocationCode = "LOC-C-07", ZoneCode = "C", AisleNo = 7, LevelNo = 1 },
            new LocationMaster { LocationId = 2, LocationCode = "LOC-D-07", ZoneCode = "D", AisleNo = 7, LevelNo = 1 });
    }

    private static void ConfigureLoadTypes(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<LoadType>();
        entity.ToTable("load_type");
        entity.HasKey(x => x.LoadTypeId).HasName("load_type_pkey");
        entity.Property(x => x.LoadTypeId).HasColumnName("load_type_id");
        entity.Property(x => x.LoadTypeName).HasColumnName("load_type_name").HasMaxLength(50).IsRequired();
        entity.HasIndex(x => x.LoadTypeName).IsUnique().HasDatabaseName("load_type_load_type_name_key");
        entity.HasData(
            new LoadType { LoadTypeId = 1, LoadTypeName = "None" },
            new LoadType { LoadTypeId = 2, LoadTypeName = "Pallet" },
            new LoadType { LoadTypeId = 3, LoadTypeName = "Carton" },
            new LoadType { LoadTypeId = 4, LoadTypeName = "Tray" });
    }

    private static void ConfigureShuttles(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ShuttleMaster>();
        entity.ToTable("shuttle_master", table =>
            table.HasCheckConstraint("shuttle_master_battery_health_check", "battery_health BETWEEN 0 AND 100"));
        entity.HasKey(x => x.ShuttleId).HasName("shuttle_master_pkey");
        entity.Property(x => x.ShuttleId).HasColumnName("shuttle_id");
        entity.Property(x => x.ShuttleCode).HasColumnName("shuttle_code").HasMaxLength(50).IsRequired();
        entity.Property(x => x.FirmwareVersion).HasColumnName("firmware_version").HasMaxLength(30);
        entity.Property(x => x.BatteryHealth).HasColumnName("battery_health");
        entity.Property(x => x.LastMaintenanceDate).HasColumnName("last_maintenance_date").HasColumnType("date");
        entity.Property(x => x.TotalOperationalHours).HasColumnName("total_operational_hours").HasDefaultValue(0);
        entity.Property(x => x.ActiveFlag).HasColumnName("active_flag").HasDefaultValue(true);
        entity.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.HasIndex(x => x.ShuttleCode).IsUnique().HasDatabaseName("idx_shuttle_code");
        entity.HasData(
            new ShuttleMaster
            {
                ShuttleId = 1, ShuttleCode = "SHUTTLE-006", FirmwareVersion = "v1.2.4",
                BatteryHealth = 93, LastMaintenanceDate = new DateOnly(2026, 11, 26), TotalOperationalHours = 3791
            },
            new ShuttleMaster
            {
                ShuttleId = 2, ShuttleCode = "SHUTTLE-008", FirmwareVersion = "v1.2.3",
                BatteryHealth = 96, LastMaintenanceDate = new DateOnly(2026, 11, 26), TotalOperationalHours = 2302
            });
    }

    private static void ConfigureErrors(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ErrorCode>();
        entity.ToTable("error_codes");
        entity.HasKey(x => x.Code).HasName("error_codes_pkey");
        entity.Property(x => x.Code).HasColumnName("error_code").HasMaxLength(20).ValueGeneratedNever();
        entity.Property(x => x.ErrorDescription).HasColumnName("error_description").HasColumnType("text").IsRequired();
        entity.Property(x => x.Severity).HasColumnName("severity").HasMaxLength(20);
        entity.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
    }

    private static void ConfigureTelemetry(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ShuttleTelemetry>();
        entity.ToTable("shuttle_telemetry", table =>
        {
            table.HasCheckConstraint("shuttle_telemetry_battery_level_check", "battery_level BETWEEN 0 AND 100");
            table.HasCheckConstraint("shuttle_telemetry_load_weight_kg_check", "load_weight_kg >= 0");
            table.HasCheckConstraint("shuttle_telemetry_shuttle_speed_check", "shuttle_speed >= 0");
            table.HasCheckConstraint("shuttle_telemetry_communication_signal_strength_check",
                "communication_signal_strength BETWEEN 0 AND 100");
        });
        entity.HasKey(x => x.TelemetryId).HasName("shuttle_telemetry_pkey");
        entity.Property(x => x.TelemetryId).HasColumnName("telemetry_id");
        entity.Property(x => x.ShuttleId).HasColumnName("shuttle_id");
        entity.Property(x => x.LocationId).HasColumnName("location_id");
        entity.Property(x => x.TemperatureC).HasColumnName("temperature_c").HasPrecision(6, 2);
        entity.Property(x => x.MotorStatus).HasColumnName("motor_status").HasMaxLength(20);
        entity.Property(x => x.AlarmStatus).HasColumnName("alarm_status").HasMaxLength(50);
        entity.Property(x => x.BatteryLevel).HasColumnName("battery_level");
        entity.Property(x => x.LoadTypeId).HasColumnName("load_type_id");
        entity.Property(x => x.LoadWeightKg).HasColumnName("load_weight_kg").HasPrecision(10, 2);
        entity.Property(x => x.ShuttleSpeed).HasColumnName("shuttle_speed").HasPrecision(10, 2);
        entity.Property(x => x.ShuttleDirection).HasColumnName("shuttle_direction").HasMaxLength(20);
        entity.Property(x => x.MotorTemperatureC).HasColumnName("motor_temperature_c").HasPrecision(6, 2);
        entity.Property(x => x.DoorStatus).HasColumnName("door_status").HasMaxLength(20);
        entity.Property(x => x.EmergencyStopActivated).HasColumnName("emergency_stop_activated").HasDefaultValue(false);
        entity.Property(x => x.LastPositionUpdate).HasColumnName("last_position_update")
            .HasColumnType("timestamp without time zone");
        entity.Property(x => x.CommunicationStatus).HasColumnName("communication_status").HasMaxLength(20);
        entity.Property(x => x.CommunicationSignalStrength).HasColumnName("communication_signal_strength");
        entity.Property(x => x.OperatingMode).HasColumnName("operating_mode").HasMaxLength(20);
        entity.Property(x => x.HoursSinceLastMaintenance).HasColumnName("hours_since_last_maintenance");
        entity.Property(x => x.TemperatureWarningLevel).HasColumnName("temperature_warning_level").HasPrecision(6, 2);
        entity.Property(x => x.ShuttleStatus).HasColumnName("shuttle_status").HasMaxLength(50);
        entity.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(20);
        entity.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.HasOne(x => x.Shuttle).WithMany(x => x.Telemetry).HasForeignKey(x => x.ShuttleId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_telemetry_shuttle");
        entity.HasOne(x => x.Location).WithMany(x => x.Telemetry).HasForeignKey(x => x.LocationId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_telemetry_location");
        entity.HasOne(x => x.LoadType).WithMany(x => x.Telemetry).HasForeignKey(x => x.LoadTypeId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_telemetry_load_type");
        entity.HasOne(x => x.Error).WithMany(x => x.Telemetry).HasForeignKey(x => x.ErrorCode)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_telemetry_error");
        entity.HasIndex(x => x.ShuttleId).HasDatabaseName("idx_telemetry_shuttle");
        entity.HasIndex(x => x.LocationId).HasDatabaseName("idx_telemetry_location");
        entity.HasIndex(x => x.AlarmStatus).HasDatabaseName("idx_telemetry_alarm_status");
        entity.HasIndex(x => x.ShuttleStatus).HasDatabaseName("idx_telemetry_status");
        entity.HasIndex(x => x.LastPositionUpdate).IsDescending().HasDatabaseName("idx_telemetry_last_update");
        entity.HasIndex(x => new { x.ShuttleId, x.LastPositionUpdate }).IsDescending(false, true)
            .HasDatabaseName("idx_telemetry_shuttle_time");
    }

    private static void ConfigureEvents(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ShuttleEvent>();
        entity.ToTable("shuttle_events");
        entity.HasKey(x => x.EventId).HasName("shuttle_events_pkey");
        entity.Property(x => x.EventId).HasColumnName("event_id");
        entity.Property(x => x.ShuttleId).HasColumnName("shuttle_id");
        entity.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(20);
        entity.Property(x => x.EventTimestamp).HasColumnName("event_timestamp").HasColumnType("timestamp without time zone");
        entity.Property(x => x.EventDescription).HasColumnName("event_description").HasColumnType("text");
        entity.Property(x => x.ResolvedFlag).HasColumnName("resolved_flag").HasDefaultValue(false);
        entity.Property(x => x.ResolvedTimestamp).HasColumnName("resolved_timestamp").HasColumnType("timestamp without time zone");
        entity.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        entity.HasOne(x => x.Shuttle).WithMany(x => x.Events).HasForeignKey(x => x.ShuttleId)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_event_shuttle");
        entity.HasOne(x => x.Error).WithMany(x => x.Events).HasForeignKey(x => x.ErrorCode)
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_event_error");
        entity.HasIndex(x => x.ShuttleId).HasDatabaseName("idx_events_shuttle");
        entity.HasIndex(x => x.EventTimestamp).IsDescending().HasDatabaseName("idx_events_timestamp");
        entity.HasIndex(x => x.ErrorCode).HasDatabaseName("idx_events_error");
    }

    private static void ConfigureDocuments(ModelBuilder modelBuilder)
    {
        var document = modelBuilder.Entity<KnowledgeDocument>();
        document.ToTable("knowledge_documents");
        document.HasKey(x => x.DocumentId).HasName("knowledge_documents_pkey");
        document.Property(x => x.DocumentId).HasColumnName("document_id");
        document.Property(x => x.DocumentName).HasColumnName("document_name").HasMaxLength(500).IsRequired();
        document.Property(x => x.DocumentType).HasColumnName("document_type").HasMaxLength(50);
        document.Property(x => x.UploadedBy).HasColumnName("uploaded_by").HasMaxLength(100);
        document.Property(x => x.UploadedDate).HasColumnName("uploaded_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");

        var chunk = modelBuilder.Entity<DocumentChunk>();
        chunk.ToTable("document_chunks");
        chunk.HasKey(x => x.ChunkId).HasName("document_chunks_pkey");
        chunk.Property(x => x.ChunkId).HasColumnName("chunk_id");
        chunk.Property(x => x.DocumentId).HasColumnName("document_id");
        chunk.Property(x => x.ChunkText).HasColumnName("chunk_text").HasColumnType("text").IsRequired();
        chunk.Property(x => x.Embedding).HasColumnName("embedding").HasColumnType("vector(1536)");
        chunk.Property(x => x.CreatedDate).HasColumnName("created_date")
            .HasColumnType("timestamp without time zone").HasDefaultValueSql("CURRENT_TIMESTAMP");
        chunk.HasOne(x => x.Document).WithMany(x => x.Chunks).HasForeignKey(x => x.DocumentId)
            .OnDelete(DeleteBehavior.Cascade).HasConstraintName("fk_chunk_document");
        // HNSW needs no training data; ivfflat returns no rows when the table is small or its lists are empty.
        chunk.HasIndex(x => x.Embedding).HasDatabaseName("idx_document_embedding")
            .HasMethod("hnsw").HasOperators("vector_cosine_ops");
    }

    private static void ConfigureCurrentStatus(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<CurrentShuttleStatus>();
        entity.HasNoKey().ToView("vw_current_shuttle_status", "wcs");
        entity.Property(x => x.ShuttleCode).HasColumnName("shuttle_code").HasMaxLength(50);
        entity.Property(x => x.LocationCode).HasColumnName("location_code").HasMaxLength(50);
        entity.Property(x => x.TemperatureC).HasColumnName("temperature_c").HasPrecision(6, 2);
        entity.Property(x => x.MotorStatus).HasColumnName("motor_status").HasMaxLength(20);
        entity.Property(x => x.AlarmStatus).HasColumnName("alarm_status").HasMaxLength(50);
        entity.Property(x => x.BatteryLevel).HasColumnName("battery_level");
        entity.Property(x => x.ShuttleSpeed).HasColumnName("shuttle_speed").HasPrecision(10, 2);
        entity.Property(x => x.ShuttleDirection).HasColumnName("shuttle_direction").HasMaxLength(20);
        entity.Property(x => x.ShuttleStatus).HasColumnName("shuttle_status").HasMaxLength(50);
        entity.Property(x => x.CommunicationStatus).HasColumnName("communication_status").HasMaxLength(20);
        entity.Property(x => x.LastPositionUpdate).HasColumnName("last_position_update").HasColumnType("timestamp without time zone");
    }
}
