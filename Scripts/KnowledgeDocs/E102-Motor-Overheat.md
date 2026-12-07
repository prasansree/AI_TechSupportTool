# Error E102 - Motor Overheat (Critical)

## What it means
The shuttle drive motor temperature (motor_temperature_c) has reached or passed the shuttle's
temperature_warning_level (normally 60-65 C). The controller raises a Critical alarm, sets the shuttle
status to Error and stops the motor to protect it.

## Typical causes
- Continuous heavy duty: many consecutive pallet moves with no idle time.
- Overloaded pallet: load_weight_kg above the rated payload.
- Blocked or dirty motor cooling vents, or a failed cooling fan.
- Worn drive bearings or a dragging wheel that increases motor load.
- High ambient temperature in the aisle.

## Troubleshooting steps
1. Confirm the alarm in the Alarms report and check motor_temperature_c in the Telemetry report for the shuttle.
2. Do not restart the shuttle immediately. Leave it idle until the motor temperature is below 45 C (about 15-20 minutes).
3. Inspect the pallet weight and rated payload; remove the load if it is overweight.
4. Inspect and clean the motor vents and confirm the cooling fan spins freely.
5. Check wheels and drive bearings for drag or noise.
6. Restart in Manual operating mode, run one empty cycle and watch the motor temperature.
7. If the temperature climbs above the warning level again within one cycle, take the shuttle out of service and raise a maintenance ticket.

## Escalation
Two E102 alarms on the same shuttle within 24 hours means the motor or cooling system needs a technician inspection.
