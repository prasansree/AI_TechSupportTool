import { useEffect, useState } from 'react'
import { getJson, type ReportFilter, type ShuttleOption } from './api'

interface Props {
  value: ReportFilter
  onChange: (value: ReportFilter) => void
}

function ReportFilters({ value, onChange }: Props) {
  const [shuttles, setShuttles] = useState<ShuttleOption[]>([])

  useEffect(() => {
    getJson<ShuttleOption[]>('/api/shuttles')
      .then(setShuttles)
      .catch(() => setShuttles([]))
  }, [])

  const update = (patch: Partial<ReportFilter>) => onChange({ ...value, ...patch })

  return (
    <div className="toolbar">
      <select value={value.shuttleId} onChange={(e) => update({ shuttleId: e.target.value })}>
        <option value="">All shuttles</option>
        {shuttles.map((s) => (
          <option key={s.shuttleId} value={s.shuttleId}>
            {s.shuttleCode}
          </option>
        ))}
      </select>
      <label>
        From <input type="date" value={value.from} max={value.to || undefined}
          onChange={(e) => update({ from: e.target.value })} />
      </label>
      <label>
        To <input type="date" value={value.to} min={value.from || undefined}
          onChange={(e) => update({ to: e.target.value })} />
      </label>
    </div>
  )
}

export default ReportFilters
