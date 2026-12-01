-- =========================================================
-- KAFKA CONNECT SINK SETUP
-- Kafka Connect (JDBC sink) writes every EquipmentStatus_topic message into
-- equipment_status_raw. The trigger below resolves the shuttle/location/load
-- codes and copies the row into shuttle_telemetry.
-- Idempotent: safe to run repeatedly.
-- =========================================================

CREATE TABLE IF NOT EXISTS equipment_status_raw
(
    raw_id                      BIGSERIAL PRIMARY KEY,
    received_at                 TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    -- Column names match the simulator's JSON fields (unquoted, so case-insensitive)
    shuttleid                   VARCHAR(50),
    locationid                  VARCHAR(50),
    temperaturec                DOUBLE PRECISION,
    motorstatus                 VARCHAR(20),
    alarmstatus                 VARCHAR(50),
    batterylevel                INTEGER,
    batteryhealth               INTEGER,
    loadweightkg                DOUBLE PRECISION,
    loadtype                    VARCHAR(50),
    shuttlespeed                DOUBLE PRECISION,
    shuttledirection            VARCHAR(20),
    motortemperaturec           DOUBLE PRECISION,
    doorstatus                  VARCHAR(20),
    emergencystopactivated      VARCHAR(10),
    lastmaintenancedate         VARCHAR(20),
    lastpositionupdate          VARCHAR(40),
    communicationstatus         VARCHAR(20),
    communicationsignalstrength INTEGER,
    firmwareversion             VARCHAR(30),
    operatingmode               VARCHAR(20),
    hourssincelastmaintenance   INTEGER,
    totaloperationalhours       INTEGER,
    temperaturewarninglevel     INTEGER,
    shuttlestatus               VARCHAR(50),
    errorcode                   VARCHAR(20),
    errordescription            TEXT
);

CREATE OR REPLACE FUNCTION equipment_status_raw_to_telemetry()
RETURNS TRIGGER AS $$
BEGIN
    -- Rows whose shuttle or location is not in the master tables stay only in the raw table
    INSERT INTO shuttle_telemetry
    (
        shuttle_id, location_id, temperature_c, motor_status, alarm_status,
        battery_level, load_type_id, load_weight_kg, shuttle_speed, shuttle_direction,
        motor_temperature_c, door_status, emergency_stop_activated, last_position_update,
        communication_status, communication_signal_strength, operating_mode,
        hours_since_last_maintenance, temperature_warning_level, shuttle_status, error_code
    )
    SELECT
        s.shuttle_id, l.location_id, NEW.temperaturec, NEW.motorstatus, NEW.alarmstatus,
        NEW.batterylevel, lt.load_type_id, NEW.loadweightkg, NEW.shuttlespeed, NEW.shuttledirection,
        NEW.motortemperaturec, NEW.doorstatus, UPPER(NEW.emergencystopactivated) = 'TRUE',
        NEW.lastpositionupdate::timestamp,
        NEW.communicationstatus, NEW.communicationsignalstrength, NEW.operatingmode,
        NEW.hourssincelastmaintenance, NEW.temperaturewarninglevel, NEW.shuttlestatus,
        ec.error_code
    FROM shuttle_master s
    JOIN location_master l ON l.location_code = NEW.locationid
    LEFT JOIN load_type lt ON lt.load_type_name = NEW.loadtype
    LEFT JOIN error_codes ec ON ec.error_code = NEW.errorcode
    WHERE s.shuttle_code = NEW.shuttleid;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

DROP TRIGGER IF EXISTS trg_equipment_status_raw_to_telemetry ON equipment_status_raw;

CREATE TRIGGER trg_equipment_status_raw_to_telemetry
AFTER INSERT ON equipment_status_raw
FOR EACH ROW EXECUTE FUNCTION equipment_status_raw_to_telemetry();
