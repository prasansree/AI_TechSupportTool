# Errors E301 (Battery Critical) and E500 (System Shutdown)

## E301 - Battery Critical
The battery_level has dropped to the critical threshold (20 percent or lower). The shuttle raises a Critical alarm,
finishes or abandons its task and should be sent to charge. The dashboard marks it High risk.

### Troubleshooting steps for E301
1. Check battery_level and the shuttle's battery_health (percentage) in the Shuttles and Telemetry pages.
2. Send the shuttle to the charging station and confirm the battery level rises during charging.
3. If the level does not rise after 15 minutes, check the charging contacts for dirt or damage and the charger status.
4. If the shuttle runs flat much faster than the rest of the fleet, check battery_health. Below 85 percent the battery should be scheduled for replacement.
5. Review the load: frequent full-pallet moves drain the battery faster.

### Battery level guide
- Above 30 percent: normal.
- 21 to 30 percent: low battery, plan a charge. The dashboard rates it Medium risk.
- 20 percent or lower: critical. Charge immediately.

## E500 - System Shutdown
The shuttle controller shut the system down because of an unrecoverable fault or a power loss. It is the most
serious error code and always leaves the shuttle stopped in Error status.

### Troubleshooting steps for E500
1. Look at the shuttle events and the readings just before the shutdown to find the first error code (for example E102 or E301); that is usually the root cause.
2. Check the battery level and battery connections. A deep discharge or loose connector can cause a shutdown.
3. Power cycle the shuttle and check that it boots and reports Online.
4. If it shuts down again, take it out of service and escalate to maintenance with the event history.
