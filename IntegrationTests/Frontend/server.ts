import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'

export const shuttles = [
  { shuttleId: 1, shuttleCode: 'SHUTTLE-006', batteryHealth: 93, totalOperationalHours: 3791, activeFlag: true },
  { shuttleId: 2, shuttleCode: 'SHUTTLE-008', batteryHealth: 96, totalOperationalHours: 2302, activeFlag: true },
  { shuttleId: 3, shuttleCode: 'SHUTTLE-001', batteryHealth: 40, totalOperationalHours: 3641, activeFlag: false },
]

// SHUTTLE-001 is the only shuttle whose latest telemetry reports an alarm.
const alarms = [
  { shuttle: shuttles[2], telemetry: { errorCode: 'E405', alarmStatus: 'Critical' } },
]

export const server = setupServer(
  http.get('/api/shuttles', () => HttpResponse.json(shuttles)),
  http.get('/api/shuttles/alarms', () => HttpResponse.json(alarms)),
)
