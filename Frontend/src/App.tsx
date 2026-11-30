import { NavLink, Navigate, Route, Routes } from 'react-router'
import ShuttlesPage from './Pages/shuttle'
import AlarmsPage from './Pages/alarms'
import TelemetryPage from './Pages/telemetry'

const tabs = [
  { to: '/shuttles', label: 'Shuttles' },
  { to: '/alarms', label: 'Alarms' },
  { to: '/telemetry', label: 'Telemetry' },
]

function App() {
  return (
    <>
      <nav className="tabs">
        {tabs.map((t) => (
          <NavLink
            key={t.to}
            to={t.to}
            className={({ isActive }) => (isActive ? 'tab active' : 'tab')}
          >
            {t.label}
          </NavLink>
        ))}
      </nav>

      <Routes>
        <Route path="/" element={<Navigate to="/shuttles" replace />} />
        <Route path="/shuttles" element={<ShuttlesPage />} />
        <Route path="/alarms" element={<AlarmsPage />} />
        <Route path="/telemetry" element={<TelemetryPage />} />
        <Route path="*" element={<p className="message">Page not found.</p>} />
      </Routes>
    </>
  )
}

export default App