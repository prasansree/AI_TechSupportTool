import { NavLink, Navigate, Route, Routes } from 'react-router'
import DashboardPage from './Pages/dashboard'
import ShuttlesPage from './Pages/shuttle'
import AlarmsPage from './Pages/alarms'
import TelemetryPage from './Pages/telemetry'
import ChatPage from './Pages/chat'

const tabs = [
  { to: '/dashboard', label: 'Dashboard' },
  { to: '/shuttles', label: 'Shuttles' },
  { to: '/alarms', label: 'Alarms' },
  { to: '/telemetry', label: 'Telemetry' },
  { to: '/chat', label: 'Assistant' },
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
        <Route path="/" element={<Navigate to="/dashboard" replace />} />
        <Route path="/dashboard" element={<DashboardPage />} />
        <Route path="/shuttles" element={<ShuttlesPage />} />
        <Route path="/alarms" element={<AlarmsPage />} />
        <Route path="/telemetry" element={<TelemetryPage />} />
        <Route path="/chat" element={<ChatPage />} />
        <Route path="*" element={<p className="message">Page not found.</p>} />
      </Routes>
    </>
  )
}

export default App