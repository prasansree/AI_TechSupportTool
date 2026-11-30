import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { describe, expect, it } from 'vitest'
import { http, HttpResponse } from 'msw'
import App from '../../../Frontend/src/App'
import { server } from '../server'

const renderShuttlesPage = () =>
  render(
    <MemoryRouter initialEntries={['/shuttles']}>
      <App />
    </MemoryRouter>,
  )

const rowFor = (code: string) => screen.getByRole('row', { name: new RegExp(code) })

describe('Shuttles page', () => {
  it('lists shuttles with health, hours, active flag and error status, then filters by code or ID', async () => {
    const user = userEvent.setup()
    renderShuttlesPage()

    expect(await screen.findByText('SHUTTLE-006')).toBeInTheDocument()
    expect(screen.getByText('3 shuttle(s)')).toBeInTheDocument()

    const healthy = within(rowFor('SHUTTLE-006'))
    expect(healthy.getByText('93%')).toBeInTheDocument()
    expect(healthy.getByText('3791')).toBeInTheDocument()
    expect(healthy.getByText('Yes')).toBeInTheDocument()
    expect(healthy.getByText('OK')).toBeInTheDocument()

    const faulty = within(rowFor('SHUTTLE-001'))
    expect(faulty.getByText('No')).toBeInTheDocument()
    expect(faulty.getByText('E405')).toBeInTheDocument()

    const search = screen.getByPlaceholderText('Search by Shuttle ID or Shuttle Code')
    await user.type(search, 'shuttle-008')
    expect(screen.getByText('1 shuttle(s)')).toBeInTheDocument()
    expect(screen.queryByText('SHUTTLE-006')).not.toBeInTheDocument()

    await user.clear(search)
    await user.type(search, '3')
    expect(screen.getByText('SHUTTLE-001')).toBeInTheDocument()
    expect(screen.queryByText('SHUTTLE-008')).not.toBeInTheDocument()
  })

  it('shows an error message when the API fails', async () => {
    server.use(http.get('/api/shuttles', () => new HttpResponse(null, { status: 500 })))
    renderShuttlesPage()

    expect(await screen.findByText(/failed \(500\)/)).toBeInTheDocument()
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
  })
})
