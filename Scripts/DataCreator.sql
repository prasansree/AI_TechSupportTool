-- ============================================
-- WCS SHUTTLE MONITORING DATABASE
-- PostgreSQL 16+
-- ============================================

-- ============================================
-- EXTENSIONS
-- ============================================

CREATE EXTENSION IF NOT EXISTS vector;

-- ============================================
-- SCHEMA
-- ============================================

CREATE SCHEMA IF NOT EXISTS wcs;

SET search_path TO wcs;

-- ============================================
-- LOCATION MASTER
-- ============================================

CREATE TABLE location_master
(
    location_id         BIGSERIAL PRIMARY KEY,
    location_code       VARCHAR(50) NOT NULL UNIQUE,
    zone_code           VARCHAR(20),
    aisle_no            INTEGER,
    level_no            INTEGER,
    created_date        TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- ============================================
-- LOAD TYPE MASTER
-- ============================================

CREATE TABLE load_type
(
    load_type_id        SERIAL PRIMARY KEY,
    load_type_name      VARCHAR(50) NOT NULL UNIQUE
);

INSERT INTO load_type(load_type_name)
VALUES
('None'),
('Pallet'),
('Carton'),
('Tray');

-- ============================================
-- SHUTTLE MASTER
-- ============================================

CREATE TABLE shuttle_master
(
    shuttle_id                  BIGSERIAL PRIMARY KEY,

    shuttle_code                VARCHAR(50) NOT NULL UNIQUE,

    firmware_version            VARCHAR(30),

    battery_health              INTEGER
                                CHECK (battery_health BETWEEN 0 AND 100),

    last_maintenance_date       DATE,

    total_operational_hours     INTEGER DEFAULT 0,

    active_flag                 BOOLEAN DEFAULT TRUE,

    created_date                TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- ============================================
-- ERROR MASTER
-- ============================================

CREATE TABLE error_codes
(
    error_code              VARCHAR(20) PRIMARY KEY,
    error_description       TEXT NOT NULL,
    severity                VARCHAR(20),
    created_date            TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- ============================================
-- SHUTTLE TELEMETRY
-- Stores every shuttle position/status update
-- ============================================

CREATE TABLE shuttle_telemetry
(
    telemetry_id                    BIGSERIAL PRIMARY KEY,

    shuttle_id                      BIGINT NOT NULL,

    location_id                     BIGINT NOT NULL,

    temperature_c                   NUMERIC(6,2),

    motor_status                    VARCHAR(20),

    alarm_status                    VARCHAR(50),

    battery_level                   INTEGER
                                    CHECK (battery_level BETWEEN 0 AND 100),

    load_type_id                    INTEGER,

    load_weight_kg                  NUMERIC(10,2)
                                    CHECK (load_weight_kg >= 0),

    shuttle_speed                   NUMERIC(10,2)
                                    CHECK (shuttle_speed >= 0),

    shuttle_direction               VARCHAR(20),

    motor_temperature_c             NUMERIC(6,2),

    door_status                     VARCHAR(20),

    emergency_stop_activated        BOOLEAN DEFAULT FALSE,

    last_position_update            TIMESTAMP NOT NULL,

    communication_status            VARCHAR(20),

    communication_signal_strength   INTEGER
                                    CHECK (
                                        communication_signal_strength
                                        BETWEEN 0 AND 100
                                    ),

    operating_mode                  VARCHAR(20),

    hours_since_last_maintenance    INTEGER,

    temperature_warning_level       NUMERIC(6,2),

    shuttle_status                  VARCHAR(50),

    error_code                      VARCHAR(20),

    created_date                    TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_telemetry_shuttle
        FOREIGN KEY(shuttle_id)
        REFERENCES shuttle_master(shuttle_id),

    CONSTRAINT fk_telemetry_location
        FOREIGN KEY(location_id)
        REFERENCES location_master(location_id),

    CONSTRAINT fk_telemetry_load_type
        FOREIGN KEY(load_type_id)
        REFERENCES load_type(load_type_id),

    CONSTRAINT fk_telemetry_error
        FOREIGN KEY(error_code)
        REFERENCES error_codes(error_code)
);

-- ============================================
-- SHUTTLE EVENT HISTORY
-- ============================================

CREATE TABLE shuttle_events
(
    event_id                BIGSERIAL PRIMARY KEY,

    shuttle_id              BIGINT NOT NULL,

    error_code              VARCHAR(20),

    event_timestamp         TIMESTAMP NOT NULL,

    event_description       TEXT,

    resolved_flag           BOOLEAN DEFAULT FALSE,

    resolved_timestamp      TIMESTAMP,

    created_date            TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_event_shuttle
        FOREIGN KEY(shuttle_id)
        REFERENCES shuttle_master(shuttle_id),

    CONSTRAINT fk_event_error
        FOREIGN KEY(error_code)
        REFERENCES error_codes(error_code)
);

-- ============================================
-- DOCUMENTS FOR RAG
-- ============================================

CREATE TABLE knowledge_documents
(
    document_id             BIGSERIAL PRIMARY KEY,

    document_name           VARCHAR(500) NOT NULL,

    document_type           VARCHAR(50),

    uploaded_by             VARCHAR(100),

    uploaded_date           TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- ============================================
-- DOCUMENT CHUNKS
-- VECTOR STORAGE
-- ============================================

CREATE TABLE document_chunks
(
    chunk_id                BIGSERIAL PRIMARY KEY,

    document_id             BIGINT NOT NULL,

    chunk_text              TEXT NOT NULL,

    embedding               VECTOR(1536),

    created_date            TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    CONSTRAINT fk_chunk_document
        FOREIGN KEY(document_id)
        REFERENCES knowledge_documents(document_id)
        ON DELETE CASCADE
);

-- ============================================
-- INDEXES
-- ============================================

CREATE INDEX idx_shuttle_code
ON shuttle_master(shuttle_code);

CREATE INDEX idx_location_code
ON location_master(location_code);

CREATE INDEX idx_telemetry_shuttle
ON shuttle_telemetry(shuttle_id);

CREATE INDEX idx_telemetry_location
ON shuttle_telemetry(location_id);

CREATE INDEX idx_telemetry_alarm_status
ON shuttle_telemetry(alarm_status);

CREATE INDEX idx_telemetry_status
ON shuttle_telemetry(shuttle_status);

CREATE INDEX idx_telemetry_last_update
ON shuttle_telemetry(last_position_update DESC);

CREATE INDEX idx_telemetry_shuttle_time
ON shuttle_telemetry(shuttle_id, last_position_update DESC);

CREATE INDEX idx_events_shuttle
ON shuttle_events(shuttle_id);

CREATE INDEX idx_events_timestamp
ON shuttle_events(event_timestamp DESC);

CREATE INDEX idx_events_error
ON shuttle_events(error_code);

-- ============================================
-- VECTOR INDEX FOR RAG SEARCH
-- ============================================

CREATE INDEX idx_document_embedding
ON document_chunks
USING ivfflat
(
    embedding vector_cosine_ops
)
WITH (lists = 100);

-- ============================================
-- SAMPLE MASTER DATA
-- ============================================

INSERT INTO location_master
(
    location_code,
    zone_code,
    aisle_no,
    level_no
)
VALUES
('LOC-C-07','C',7,1),
('LOC-D-07','D',7,1);

INSERT INTO shuttle_master
(
    shuttle_code,
    firmware_version,
    battery_health,
    last_maintenance_date,
    total_operational_hours
)
VALUES
('SHUTTLE-006','v1.2.4',93,'2026-11-26',3791),
('SHUTTLE-008','v1.2.3',96,'2026-11-26',2302);

-- ============================================
-- VIEW FOR CURRENT SHUTTLE STATUS
-- ============================================

CREATE OR REPLACE VIEW vw_current_shuttle_status AS
SELECT
    s.shuttle_code,
    l.location_code,
    t.temperature_c,
    t.motor_status,
    t.alarm_status,
    t.battery_level,
    t.shuttle_speed,
    t.shuttle_direction,
    t.shuttle_status,
    t.communication_status,
    t.last_position_update
FROM shuttle_telemetry t
INNER JOIN shuttle_master s
    ON s.shuttle_id = t.shuttle_id
INNER JOIN location_master l
    ON l.location_id = t.location_id;

-- ============================================
-- REPORTING QUERY EXAMPLES
-- ============================================

-- Active alarms
-- SELECT * FROM shuttle_telemetry
-- WHERE alarm_status <> 'None';

-- Low battery shuttles
-- SELECT * FROM shuttle_telemetry
-- WHERE battery_level < 20;

-- Latest shuttle status
-- SELECT *
-- FROM vw_current_shuttle_status;

-- Most recent telemetry
-- SELECT *
-- FROM shuttle_telemetry
-- ORDER BY last_position_update DESC;