# Shuttle status and telemetry field reference

## Shuttle status (shuttle_status)
- Moving: travelling to a location, speed above 0.
- Idle: stopped, no task, no load.
- Loading: picking up a load at a location.
- Unloading: putting a load down at a location.
- Error: the shuttle stopped because of an error code. Look up the code in the error guides.

## Motor status (motor_status)
- Running: motor is driving.
- Stopped: motor is not driving (normal when Idle).

## Other telemetry fields
- temperature_c: ambient or body temperature of the shuttle.
- motor_temperature_c: drive motor temperature. Compare with temperature_warning_level (60-65 C).
- battery_level: current charge, 0-100 percent.
- shuttle_speed: speed of the shuttle; 0 when stopped.
- load_type and load_weight_kg: what the shuttle carries (None or Pallet) and its weight.
- door_status: Open or Closed. Open while moving raises E405.
- emergency_stop_activated: true when the safety stop was triggered.
- communication_status and communication_signal_strength: link to the WCS (Online/Offline) and signal 0-100.
- operating_mode: Automatic (WCS controls the shuttle) or Manual (operator controls it).
- hours_since_last_maintenance: operating hours since the last service.
- location_code: where the shuttle is, for example LOC-C-07 (zone C, aisle 7, level 1).

## Error codes
- E102 Motor Overheat
- E215 Communication Failure
- E301 Battery Critical
- E405 Door Malfunction
- E500 System Shutdown
