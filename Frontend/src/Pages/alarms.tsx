import { useEffect, useState } from 'react'
import {
  emptyFilter, formatDateTime, formatNumber, getJson, reportQuery,
  type AlarmReportItem, type ReportFilter,
} from '../api'
import ReportFilters from '../ReportFilters'

function Alarms() {
  const [filter, setFilter] = useState<ReportFilter>(emptyFilter)
  const [items, setItems] = useState<AlarmReportItem[]>([])
  const [loading, setLoading] = useState(true)
  const [failure, setFailure] = useState<string | null>(null)

  useEffect(() => {
    let current = true
    getJson<AlarmReportItem[]>(`/api/reports/alarms${reportQuery(filter)}`)
      .then((data) => {
        if (!current) return
        setItems(data)
        setFailure(null)
      })
      .catch((e: Error) => current && setFailure(e.message))
      .finally(() => current && setLoading(false))
    return () => {
      current = false
    }
  }, [filter])

  return (
    <main className="page">
      <h1>Alarm Report</h1>
      <ReportFilters
        value={filter}
        onChange={(next) => {
          setLoading(true)
          setFilter(next)
        }}
      />

      {loading && <p className="message">Loading…</p>}
      {failure && <p className="message error">{failure}</p>}

      {!loading && !failure && (
        <table>
          <thead>
            <tr>
              <th>Time</th>
              <th>Shuttle</th>
              <th>Alarm</th>
              <th>Error</th>
              <th>Severity</th>
              <th>Status</th>
              <th>Temp °C</th>
              <th>Battery</th>
            </tr>
          </thead>
          <tbody>
            {items.map((a) => (
              <tr key={a.telemetryId}>
                <td>{formatDateTime(a.timestamp)}</td>
                <td>{a.shuttleCode}</td>
                <td>
                  <span className="badge error">{a.alarmStatus}</span>
                </td>
                <td>{a.errorCode ? `${a.errorCode} – ${a.errorDescription ?? ''}` : '—'}</td>
                <td>{a.severity ?? '—'}</td>
                <td>{a.shuttleStatus ?? '—'}</td>
                <td>{formatNumber(a.temperatureC)}</td>
                <td>{a.batteryLevel === null ? '—' : `${a.batteryLevel}%`}</td>
              </tr>
            ))}
            {items.length === 0 && (
              <tr>
                <td colSpan={8}>No alarms found.</td>
              </tr>
            )}
          </tbody>
        </table>
      )}
    </main>
  )
}

export default Alarms
