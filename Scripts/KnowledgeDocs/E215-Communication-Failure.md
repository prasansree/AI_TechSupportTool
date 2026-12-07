# Error E215 - Communication Failure (Critical)

## What it means
The shuttle lost its wireless link to the warehouse control system (WCS). communication_status changes from
Online to Offline or Degraded and communication_signal_strength drops. The shuttle cannot receive new
tasks and stops at its current location.

## Signal strength guide (communication_signal_strength, 0-100)
- 70 and above: good.
- 40 to 69: acceptable but watch for drops, especially in the far aisles.
- Below 40: weak. The dashboard rates the shuttle Medium risk and an E215 is likely.

## Typical causes
- Weak coverage at the shuttle's location (dead zone behind racking or at the end of an aisle).
- Faulty or loose antenna on the shuttle.
- Access point offline or overloaded.
- Interference from other wireless equipment.
- Shuttle firmware that is behind the fleet version.

## Troubleshooting steps
1. Check communication_status and signal strength in the Telemetry report. Note the location_code where the drop happened.
2. If several shuttles report E215 in the same zone, treat it as an access point problem and check the zone's access point first.
3. If only one shuttle is affected, check its antenna connector and cable.
4. Power cycle the shuttle communication module, then confirm the status returns to Online.
5. Compare firmware_version against the rest of the fleet and update if it is older.
6. Move the shuttle to a location with good coverage and observe the signal strength for 10 minutes.

## Escalation
Repeated E215 at the same location code: ask the network team to survey coverage in that aisle.
