import { useEffect, useMemo, useState } from 'react'
import { getJson } from '../api'

interface Shuttle {
  shuttleId: number
  shuttleCode: string
  batteryHealth: number | null
  totalOperationalHours: number | null
  activeFlag: boolean | null
}

interface ShuttleAlarm {
  shuttle: Shuttle
  telemetry: { errorCode: string | null; alarmStatus: string | null }
}


function Shuttle() {
  const [shuttles, setShuttles] = useState<Shuttle[]>([])
  const [errors, setErrors] = useState<Map<number, string>>(new Map())
  const [search, setSearch] = useState('')
  const [loading, setLoading] = useState(true)
  const [failure, setFailure] = useState<string | null>(null)

  useEffect(() => {
    Promise.all([
      getJson<Shuttle[]>('/api/shuttles'),
      getJson<ShuttleAlarm[]>('/api/shuttles/alarms'),
    ])
      .then(([list, alarms]) => {
        setShuttles(list)
        setErrors(
          new Map(
            alarms.map((a) => [
              a.shuttle.shuttleId,
              a.telemetry.errorCode ?? a.telemetry.alarmStatus ?? 'Alarm',
            ]),
          ),
        )
      })
      .catch((e: Error) => setFailure(e.message))
      .finally(() => setLoading(false))
  }, [])

  const filtered = useMemo(() => {
    const term = search.trim().toLowerCase()
    if (!term) return shuttles
    return shuttles.filter(
      (s) =>
        String(s.shuttleId).includes(term) ||
        s.shuttleCode.toLowerCase().includes(term),
    )
  }, [shuttles, search])

  return (
    <main className="page">
      <h1>Shuttles</h1>
      <div className="toolbar">
        <input
          type="search"
          placeholder="Search by Shuttle ID or Shuttle Code"
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <span>{filtered.length} shuttle(s)</span>
      </div>

      {loading && <p className="message">Loading…</p>}
      {failure && <p className="message error">{failure}</p>}

      {!loading && !failure && (
        <table>
          <thead>
            <tr>
              <th>Shuttle Code</th>
              <th>Health</th>
              <th>Total Operation Hours</th>
              <th>Active</th>
              <th>Error Status</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map((s) => {
              const error = errors.get(s.shuttleId)
              return (
                <tr key={s.shuttleId}>
                  <td>{s.shuttleCode}</td>
                  <td>{s.batteryHealth === null ? '—' : `${s.batteryHealth}%`}</td>
                  <td>{s.totalOperationalHours ?? '—'}</td>
                  <td>{s.activeFlag ? 'Yes' : 'No'}</td>
                  <td>
                    <span className={`badge ${error ? 'error' : 'ok'}`}>
                      {error ?? 'OK'}
                    </span>
                  </td>
                </tr>
              )
            })}
            {filtered.length === 0 && (
              <tr>
                <td colSpan={5}>No shuttles found.</td>
              </tr>
            )}
          </tbody>
        </table>
      )}
    </main>
  )
}

export default Shuttle
