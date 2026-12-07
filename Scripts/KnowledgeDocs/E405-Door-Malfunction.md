# Error E405 - Door Malfunction (Critical)

## What it means
The shuttle's access door status (door_status) does not match the expected state: the door reads Open while
the shuttle is moving, or the door sensor reports an invalid value. For safety the shuttle stops and may
activate the emergency stop (emergency_stop_activated = true).

## Typical causes
- Door physically ajar because of a misplaced load or debris in the door frame.
- Dirty, misaligned or failed door sensor.
- Damaged sensor cable or connector.
- Door latch worn or not engaging.

## Troubleshooting steps
1. Check door_status and emergency_stop_activated in the Telemetry report for the shuttle.
2. Make sure the shuttle is stopped and the area around the aisle is clear before approaching it.
3. Inspect the door and frame for debris, damage or a pallet overhang, and close the door fully.
4. Clean the door sensor and check that it is aligned with its target.
5. Check the sensor cable and connector for damage or looseness.
6. Reset the emergency stop only after the door shows Closed, then run one empty cycle in Manual mode.
7. If E405 returns, replace the sensor or latch and log the repair in the shuttle events.

## Safety note
Never bypass the door interlock to keep a shuttle running.
