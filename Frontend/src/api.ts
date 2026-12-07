export async function getJson<T>(url: string): Promise<T> {
  const response = await fetch(url)
  if (!response.ok) throw new Error(`${url} failed (${response.status})`)
  return response.json() as Promise<T>
}

export interface ShuttleOption {
  shuttleId: number
  shuttleCode: string
}

export interface AlarmReportItem {
  telemetryId: number
  shuttleId: number
  shuttleCode: string
  alarmStatus: string
  errorCode: string | null
  errorDescription: string | null
  severity: string | null
  shuttleStatus: string | null
  temperatureC: number | null
  batteryLevel: number | null
  timestamp: string
}

export interface TelemetrySummary {
  shuttleId: number
  shuttleCode: string
  readingCount: number
  alarmCount: number
  averageTemperatureC: number | null
  maxTemperatureC: number | null
  averageBatteryLevel: number | null
  averageSpeed: number | null
  lastReadingAt: string | null
}

export interface TelemetryReading {
  telemetryId: number
  temperatureC: number | null
  motorStatus: string | null
  alarmStatus: string | null
  batteryLevel: number | null
  shuttleSpeed: number | null
  shuttleStatus: string | null
  communicationStatus: string | null
  errorCode: string | null
  lastPositionUpdate: string
}

export interface DashboardShuttle {
  shuttleId: number
  shuttleCode: string
  shuttleStatus: string | null
  alarmStatus: string
  batteryLevel: number | null
  motorTemperatureC: number | null
  signalStrength: number | null
  batteryHealth: number | null
  risk: 'High' | 'Medium' | 'Low'
  lastReadingAt: string
}

export interface Dashboard {
  shuttleCount: number
  highRiskCount: number
  mediumRiskCount: number
  lowRiskCount: number
  activeAlarmCount: number
  averageBatteryLevel: number | null
  criticalBatteryThreshold: number
  shuttles: DashboardShuttle[]
}

export interface ReportFilter {
  shuttleId: string
  from: string
  to: string
}

export const emptyFilter: ReportFilter = { shuttleId: '', from: '', to: '' }

export interface ChatMessage {
  role: 'user' | 'assistant'
  content: string
}

export interface ChatSource {
  documentId: number
  documentName: string
  excerpt: string
  distance: number
}

export interface ChatReply {
  answer: string
  sources: ChatSource[]
  shuttles: string[]
}

export async function askChat(message: string, history: ChatMessage[]): Promise<ChatReply> {
  const response = await fetch('/api/chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ message, history }),
  })
  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as { detail?: string; title?: string } | null
    throw new Error(problem?.detail ?? problem?.title ?? `Chat failed (${response.status})`)
  }
  return response.json() as Promise<ChatReply>
}

// Date inputs give whole days, so "to" is extended to the end of that day.
export function reportQuery({ shuttleId, from, to }: ReportFilter, extra: Record<string, string> = {}) {
  const params = new URLSearchParams(extra)
  if (shuttleId) params.set('shuttleId', shuttleId)
  if (from) params.set('from', `${from}T00:00:00`)
  if (to) params.set('to', `${to}T23:59:59.999`)
  const query = params.toString()
  return query ? `?${query}` : ''
}

export const formatDateTime = (value: string | null) =>
  value ? new Date(value).toLocaleString() : '—'

export const formatNumber = (value: number | null, digits = 1) =>
  value === null ? '—' : value.toFixed(digits)