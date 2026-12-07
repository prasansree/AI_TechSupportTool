import { useEffect, useState } from 'react'
import { formatNumber, getJson, type Dashboard, type DashboardShuttle } from '../api'

interface BarChartProps {
  title: string
  rows: DashboardShuttle[]
  value: (s: DashboardShuttle) => number | null
  max: number
  unit?: string
  threshold?: number
  thresholdLabel?: string
}

function BarChart({ title, rows, value, max, unit = '', threshold, thresholdLabel }: BarChartProps) {
  return (
    <section className="card">
      <h2>{title}</h2>
      {threshold !== undefined && (
        <p className="hint">
          {thresholdLabel}: {threshold}
          {unit}
        </p>
      )}
      {rows.map((s) => {
        const v = value(s)
        const belowThreshold = threshold !== undefined && v !== null && v <= threshold
        return (
          <div className="bar-row" key={s.shuttleId}>
            <span className="bar-label">{s.shuttleCode}</span>
            <div className="bar-track">
              {v !== null && (
                <div
                  className={`bar-fill${belowThreshold ? ' danger' : ''}`}
                  style={{ width: `${Math.min(100, (v / max) * 100)}%` }}
                />
              )}
            </div>
            <span className="bar-value">{v === null ? '—' : `${formatNumber(v, 0)}${unit}`}</span>
          </div>
        )
      })}
    </section>
  )
}

function Kpi({ label, value, tone }: { label: string; value: number | string; tone?: string }) {
  return (
    <div className={`kpi${tone ? ` ${tone}` : ''}`}>
      <div className="kpi-value">{value}</div>
      <div className="kpi-label">{label}</div>
    </div>
  )
}

function DashboardPage() {
  const [data, setData] = useState<Dashboard | null>(null)
  const [failure, setFailure] = useState<string | null>(null)

  useEffect(() => {
    let current = true
    getJson<Dashboard>('/api/reports/dashboard')
      .then((d) => current && setData(d))
      .catch((e: Error) => current && setFailure(e.message))
    return () => {
      current = false
    }
  }, [])

  if (failure) return <p className="message error">{failure}</p>
  if (!data) return <p className="message">Loading…</p>

  const countBy = (key: (s: DashboardShuttle) => string) => {
    const counts = new Map<string, number>()
    data.shuttles.forEach((s) => counts.set(key(s), (counts.get(key(s)) ?? 0) + 1))
    return [...counts.entries()].sort((a, b) => b[1] - a[1])
  }
  const alarms = countBy((s) => s.alarmStatus)
  const statuses = countBy((s) => s.shuttleStatus ?? 'Unknown')
  const maxAlarm = Math.max(1, ...alarms.map(([, n]) => n))
  const maxStatus = Math.max(1, ...statuses.map(([, n]) => n))
  const maxMotorTemp = Math.max(1, ...data.shuttles.map((s) => s.motorTemperatureC ?? 0))

  return (
    <main className="page">
      <h1>Shuttle Fleet Dashboard</h1>
      <p className="hint">
        Based on the latest reading of each shuttle. Risk is rule-based: High = critical alarm, error status,
        emergency stop or battery ≤ {data.criticalBatteryThreshold}%; Medium = any other active alarm, low
        battery, weak signal or motor temperature above its warning level.
      </p>

      <div className="kpis">
        <Kpi label="Shuttles" value={data.shuttleCount} />
        <Kpi label="At-risk shuttles" value={data.highRiskCount + data.mediumRiskCount} />
        <Kpi label="High risk" value={data.highRiskCount} tone="high" />
        <Kpi label="Medium risk" value={data.mediumRiskCount} tone="medium" />
        <Kpi label="Low risk" value={data.lowRiskCount} tone="low" />
        <Kpi label="Active alarms" value={data.activeAlarmCount} />
        <Kpi
          label="Avg battery"
          value={data.averageBatteryLevel === null ? '—' : `${data.averageBatteryLevel.toFixed(0)}%`}
        />
      </div>

      <div className="grid">
        <section className="card">
          <h2>Fleet Status</h2>
          {statuses.map(([name, n]) => (
            <div className="bar-row" key={name}>
              <span className="bar-label">{name}</span>
              <div className="bar-track">
                <div className="bar-fill" style={{ width: `${(n / maxStatus) * 100}%` }} />
              </div>
              <span className="bar-value">{n}</span>
            </div>
          ))}
        </section>

        <section className="card">
          <h2>Total Alarm</h2>
          {alarms.map(([name, n]) => (
            <div className="bar-row" key={name}>
              <span className="bar-label">{name}</span>
              <div className="bar-track">
                <div
                  className={`bar-fill${name === 'None' ? '' : ' danger'}`}
                  style={{ width: `${(n / maxAlarm) * 100}%` }}
                />
              </div>
              <span className="bar-value">{n}</span>
            </div>
          ))}
        </section>

        <BarChart
          title="Battery Status"
          rows={data.shuttles}
          value={(s) => s.batteryLevel}
          max={100}
          unit="%"
          threshold={data.criticalBatteryThreshold}
          thresholdLabel="Critical threshold"
        />
        <BarChart
          title="Motor Temp"
          rows={data.shuttles}
          value={(s) => s.motorTemperatureC}
          max={maxMotorTemp}
          unit=" °C"
        />
        <BarChart title="Battery Health" rows={data.shuttles} value={(s) => s.batteryHealth} max={100} unit="%" />
        <BarChart
          title="Communication Signal Strength"
          rows={data.shuttles}
          value={(s) => s.signalStrength}
          max={100}
        />
      </div>

      <section>
        <h2>Shuttle Risk</h2>
        <table>
          <thead>
            <tr>
              <th>Shuttle</th>
              <th>Status</th>
              <th>Alarm</th>
              <th>Risk</th>
            </tr>
          </thead>
          <tbody>
            {data.shuttles.map((s) => (
              <tr key={s.shuttleId}>
                <td>{s.shuttleCode}</td>
                <td>{s.shuttleStatus ?? '—'}</td>
                <td>{s.alarmStatus}</td>
                <td>
                  <span className={`badge ${s.risk === 'Low' ? 'ok' : s.risk === 'High' ? 'error' : ''}`}>
                    {s.risk}
                  </span>
                </td>
              </tr>
            ))}
            {data.shuttles.length === 0 && (
              <tr>
                <td colSpan={4}>No telemetry yet.</td>
              </tr>
            )}
          </tbody>
        </table>
      </section>
    </main>
  )
}

export default DashboardPage
