# Shuttle preventive maintenance guide

## Maintenance intervals
- Every 500 operating hours since the last maintenance (hours_since_last_maintenance): full inspection.
- Every 30 days regardless of hours: visual check, clean sensors, door and vents.
- Before returning any shuttle after a Critical alarm: run one empty cycle in Manual mode.

A shuttle with more than 500 hours since the last maintenance should be scheduled for service even if it shows no alarms.

## Inspection checklist
1. Drive wheels and bearings: wear, noise, play.
2. Motor and cooling vents: clean, fan spins freely. Motor temperature normally stays between 40 and 60 C.
3. Battery: connections tight, charging contacts clean. Battery health (battery_health) should be 85 percent or higher.
4. Door and door sensor: closes fully, sensor aligned and clean.
5. Antenna and communication module: connectors tight, signal strength normally above 40.
6. Firmware: all shuttles should run the same version. Update shuttles on an older firmware_version.

## Battery health
- 90 to 100 percent: healthy.
- 85 to 89 percent: monitor.
- Below 85 percent: plan battery replacement.

## Records
After each maintenance, update last_maintenance_date for the shuttle and record any repair as a shuttle event.
