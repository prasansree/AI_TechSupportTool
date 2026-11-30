import { useEffect, useState } from 'react'
import {
  emptyFilter, formatDateTime, formatNumber, getJson, reportQuery,
  type ReportFilter, type TelemetryReading, type TelemetrySummary,
} from '../api'
import ReportFilters from '../ReportFilters'

function Telemetry() {
  const [filter, setFilter] = useState<ReportFilter>(emptyFilter)
  const [summary, setSummary] = useState<TelemetrySummary[]>([])
  const [loading, setLoading] = useState(true)
  const [failure, setFailure] = useState<string | null>(null)
  const [selected, setSelected] = useState<TelemetrySummary | null>(null)
  const [readings, setReadings] = useState<TelemetryReading[]>([])
  const [readingsFailure, setReadingsFailure] = useState<string | null>(null)

  useEffect(() => {
    let current = true
    getJson<TelemetrySummary[]>(`/api/reports/telemetry${reportQuery(filter)}`)
      .then((data) => {
        if (!current) return
        setSummary(data)
        setFailure(null)
      })
      .catch((e: Error) => current && setFailure(e.message))
      .finally(() => current && setLoading(false))
    return () => {
      current = false
    }
  }, [filter])

  useEffect(() => {
    if (!selected) return
    let current = true
    getJson<TelemetryReading[]>(
      `/api/reports/telemetry/${selected.shuttleId}${reportQuery({ ...filter, shuttleId: '' }, { limit: '100' })}`,
    )
      .then((data) => {
        if (!current) return
        setReadings(data)
        setReadingsFailure(null)
      })
      .catch((e: Error) => current && setReadingsFailure(e.message))
    return () => {
      current = false
    }
  }, [selected, filter])

  return (
    <main className="page">
      <h1>Telemetry Report</h1>
      <ReportFilters
        value={filter}
        onChange={(next) => {
          setLoading(true)
          setSelected(null)
          setFilter(next)
        }}
      />

      {loading && <p className="message">Loading…</p>}
      {failure && <p className="message error">{failure}</p>}

      {!loading && !failure && (
        <table>
          <thead>
            <tr>
              <th>Shuttle</th>
              <th>Readings</th>
              <th>Alarms</th>
              <th>Avg Temp °C</th>
              <th>Max Temp °C</th>
              <th>Avg Battery</th>
              <th>Avg Speed</th>
              <th>Last Reading</th>
            </tr>
          </thead>
          <tbody>
            {summary.map((s) => (
              <tr
                key={s.shuttleId}
                className={`clickable${selected?.shuttleId === s.shuttleId ? ' selected' : ''}`}
                onClick={() => {
                  setReadings([])
                  setReadingsFailure(null)
                  setSelected(s)
                }}
              >
                <td>{s.shuttleCode}</td>
                <td>{s.readingCount}</td>
                <td>
                  <span className={`badge ${s.alarmCount > 0 ? 'error' : 'ok'}`}>{s.alarmCount}</span>
                </td>
                <td>{formatNumber(s.averageTemperatureC)}</td>
                <td>{formatNumber(s.maxTemperatureC)}</td>
                <td>{s.averageBatteryLevel === null ? '—' : `${s.averageBatteryLevel.toFixed(0)}%`}</td>
                <td>{formatNumber(s.averageSpeed, 2)}</td>
                <td>{formatDateTime(s.lastReadingAt)}</td>
              </tr>
            ))}
            {summary.length === 0 && (
              <tr>
                <td colSpan={8}>No shuttles found.</td>
              </tr>
            )}
          </tbody>
        </table>
      )}

      {selected && (
        <section>
          <h2>Latest readings – {selected.shuttleCode}</h2>
          {readingsFailure && <p className="message error">{readingsFailure}</p>}
          <table>
            <thead>
              <tr>
                <th>Time</th>
                <th>Temp °C</th>
                <th>Battery</th>
                <th>Speed</th>
                <th>Motor</th>
                <th>Status</th>
                <th>Comms</th>
                <th>Alarm</th>
                <th>Error</th>
              </tr>
            </thead>
            <tbody>
              {readings.map((r) => (
                <tr key={r.telemetryId}>
                  <td>{formatDateTime(r.lastPositionUpdate)}</td>
                  <td>{formatNumber(r.temperatureC)}</td>
                  <td>{r.batteryLevel === null ? '—' : `${r.batteryLevel}%`}</td>
                  <td>{formatNumber(r.shuttleSpeed, 2)}</td>
                  <td>{r.motorStatus ?? '—'}</td>
                  <td>{r.shuttleStatus ?? '—'}</td>
                  <td>{r.communicationStatus ?? '—'}</td>
                  <td>{r.alarmStatus ?? '—'}</td>
                  <td>{r.errorCode ?? '—'}</td>
                </tr>
              ))}
              {readings.length === 0 && !readingsFailure && (
                <tr>
                  <td colSpan={9}>No readings in this period.</td>
                </tr>
              )}
            </tbody>
          </table>
        </section>
      )}
    </main>
  )
}

export default Telemetry
