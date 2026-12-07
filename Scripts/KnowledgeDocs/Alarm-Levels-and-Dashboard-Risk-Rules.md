# Alarm levels and dashboard risk rules

## Alarm status values (alarm_status)
- None: no active alarm.
- Warning: a value is outside its normal range but the shuttle can keep working. Investigate during the shift.
- Critical: the shuttle has stopped or is about to stop. Act immediately.

Every Critical alarm is normally linked to an error code (E102, E215, E301, E405, E500). Check the error
description in the Alarms report.

## Risk levels on the Shuttle Fleet Dashboard
Risk is rule-based and uses each shuttle's latest reading.

High risk if any of these is true:
- alarm status is Critical
- shuttle status is Error
- emergency stop is activated
- battery level is 20 percent or lower

Medium risk if it is not High and any of these is true:
- any other active alarm (for example Warning)
- battery level is 30 percent or lower
- communication signal strength is below 40
- motor temperature is at or above the shuttle's temperature warning level

Low risk: none of the above.

## What to do
- High risk: attend the shuttle now, follow the guide for its error code.
- Medium risk: plan an action this shift (charge, inspect, check coverage).
- Low risk: no action needed.
