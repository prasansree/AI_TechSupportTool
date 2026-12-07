-- =========================================================
-- WCS TECH SUPPORT TOOL
-- COMPLETE DATABASE SEED SCRIPT
-- PostgreSQL
-- =========================================================

-- =========================================================
-- LOAD TYPES
-- =========================================================

INSERT INTO load_type (load_type_name)
VALUES
('None'),
('Pallet')
ON CONFLICT DO NOTHING;

-- =========================================================
-- LOCATIONS
-- =========================================================

INSERT INTO location_master
(
    location_code,
    zone_code,
    aisle_no,
    level_no
)
VALUES
('LOC-A-01','A',1,1),
('LOC-A-04','A',4,1),
('LOC-C-07','C',7,1),
('LOC-D-07','D',7,1)
ON CONFLICT (location_code) DO NOTHING;

-- =========================================================
-- SHUTTLES
-- =========================================================

INSERT INTO shuttle_master
(
    shuttle_code,
    firmware_version,
    battery_health,
    last_maintenance_date,
    total_operational_hours
)
VALUES
('SHUTTLE-001','v1.1.9',93,'2026-11-20',3641),
('SHUTTLE-002','v1.1.8',94,'2026-11-27',3043),
('SHUTTLE-006','v1.2.4',93,'2026-11-26',3791),
('SHUTTLE-008','v1.2.3',96,'2026-11-26',2302)
ON CONFLICT (shuttle_code) DO NOTHING;

-- =========================================================
-- ERROR CODES
-- =========================================================

INSERT INTO error_codes
(
    error_code,
    error_description,
    severity
)
VALUES
('E102', 'Motor Overheat', 'Critical'),
('E215', 'Communication Failure', 'Critical'),
('E301', 'Battery Critical', 'Critical'),
('E405', 'Door Malfunction', 'Critical'),
('E500', 'System Shutdown', 'Critical')
ON CONFLICT (error_code) DO NOTHING;

-- =========================================================
-- SHUTTLE TELEMETRY
-- =========================================================

INSERT INTO shuttle_telemetry
(
    shuttle_id,
    location_id,
    temperature_c,
    motor_status,
    alarm_status,
    battery_level,
    load_type_id,
    load_weight_kg,
    shuttle_speed,
    shuttle_direction,
    motor_temperature_c,
    door_status,
    emergency_stop_activated,
    last_position_update,
    communication_status,
    communication_signal_strength,
    operating_mode,
    hours_since_last_maintenance,
    temperature_warning_level,
    shuttle_status,
    error_code
)
VALUES

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-008'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-D-07'),
    19.9,
    'Stopped',
    'None',
    78,
    (SELECT load_type_id FROM load_type WHERE load_type_name='None'),
    0,
    0,
    'Stopped',
    56.5,
    'Closed',
    FALSE,
    '2026-11-28 20:35:32',
    'Online',
    75,
    'Manual',
    49,
    60,
    'Idle',
    NULL
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-C-07'),
    23.4,
    'Running',
    'None',
    69,
    (SELECT load_type_id FROM load_type WHERE load_type_name='Pallet'),
    170,
    1.1,
    'Forward',
    55.1,
    'Closed',
    FALSE,
    '2026-11-28 19:52:32',
    'Online',
    71,
    'Manual',
    53,
    60,
    'Moving',
    NULL
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-C-07'),
    22.2,
    'Running',
    'None',
    51,
    (SELECT load_type_id FROM load_type WHERE load_type_name='Pallet'),
    187,
    0.8,
    'Stopped',
    53.8,
    'Closed',
    FALSE,
    '2026-11-28 20:04:32',
    'Online',
    49,
    'Manual',
    458,
    60,
    'Unloading',
    NULL
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-C-07'),
    24.8,
    'Fault',
    'Critical',
    50,
    (SELECT load_type_id FROM load_type WHERE load_type_name='None'),
    0,
    0,
    'Stopped',
    44.0,
    'Open',
    TRUE,
    '2026-11-28 19:55:32',
    'Online',
    53,
    'Manual',
    374,
    60,
    'Error',
    'E102'
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-001'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-A-01'),
    19.2,
    'Stopped',
    'Critical',
    28,
    (SELECT load_type_id FROM load_type WHERE load_type_name='None'),
    0,
    0,
    'Stopped',
    39.4,
    'Open',
    TRUE,
    '2026-11-28 20:30:32',
    'Offline',
    35,
    'Automatic',
    196,
    65,
    'Error',
    'E405'
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-C-07'),
    24.1,
    'Fault',
    'Critical',
    46,
    (SELECT load_type_id FROM load_type WHERE load_type_name='None'),
    0,
    0,
    'Stopped',
    60.6,
    'Open',
    TRUE,
    '2026-11-28 20:01:32',
    'Online',
    51,
    'Manual',
    561,
    60,
    'Error',
    'E215'
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-002'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-A-04'),
    24.6,
    'Stopped',
    'None',
    83,
    (SELECT load_type_id FROM load_type WHERE load_type_name='None'),
    0,
    0,
    'Stopped',
    73.8,
    'Closed',
    FALSE,
    '2026-11-28 19:45:32',
    'Online',
    57,
    'Manual',
    30,
    60,
    'Idle',
    NULL
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    (SELECT location_id FROM location_master WHERE location_code='LOC-C-07'),
    22.9,
    'Running',
    'Warning',
    43,
    (SELECT load_type_id FROM load_type WHERE load_type_name='Pallet'),
    152,
    0.2,
    'Stopped',
    72.5,
    'Closed',
    FALSE,
    '2026-11-28 19:51:32',
    'Online',
    73,
    'Manual',
    523,
    60,
    'Loading',
    NULL
);

-- =========================================================
-- SHUTTLE EVENTS
-- =========================================================

INSERT INTO shuttle_events
(
    shuttle_id,
    error_code,
    event_timestamp,
    event_description,
    resolved_flag
)
VALUES

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    'E102',
    CURRENT_TIMESTAMP - INTERVAL '4 hour',
    'Motor temperature exceeded configured threshold',
    TRUE
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-006'),
    'E215',
    CURRENT_TIMESTAMP - INTERVAL '2 hour',
    'Communication link lost between shuttle and controller',
    FALSE
),

(
    (SELECT shuttle_id FROM shuttle_master WHERE shuttle_code='SHUTTLE-001'),
    'E405',
    CURRENT_TIMESTAMP - INTERVAL '30 minute',
    'Door failed safety validation during operation',
    FALSE
);

-- =========================================================
-- SAMPLE REPORTING QUERIES
-- =========================================================

-- Active Alarms
-- SELECT * FROM shuttle_telemetry
-- WHERE alarm_status IN ('Warning','Critical');

-- Offline Shuttles
-- SELECT * FROM shuttle_telemetry
-- WHERE communication_status='Offline';

-- Low Battery
-- SELECT * FROM shuttle_telemetry
-- WHERE battery_level < 30;

-- Maintenance Due
-- SELECT * FROM shuttle_telemetry
-- WHERE hours_since_last_maintenance > 500;

-- Most Common Errors
-- SELECT error_code, COUNT(*)
-- FROM shuttle_telemetry
-- WHERE error_code IS NOT NULL
-- GROUP BY error_code;

-- Latest Shuttle Status
-- SELECT *
-- FROM shuttle_telemetry
-- ORDER BY last_position_update DESC;