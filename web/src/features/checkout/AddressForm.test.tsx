import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { SaveAddressRequest } from '../../types/api'
import { AddressForm } from './AddressForm'

describe('AddressForm', () => {
  it('shows a message for every invalid field and does not submit', async () => {
    const onSubmit = vi.fn<(values: SaveAddressRequest) => Promise<void>>().mockResolvedValue(undefined)
    render(<AddressForm onSubmit={onSubmit} />)

    await userEvent.type(screen.getByLabelText('Phone'), '123')
    await userEvent.type(screen.getByLabelText('Postal code'), '34')
    await userEvent.click(screen.getByRole('button', { name: 'Save address' }))

    expect(await screen.findByText('10–20 digits')).toBeInTheDocument()
    expect(screen.getByText('5 digits')).toBeInTheDocument()
    expect(screen.getAllByText('Required').length).toBeGreaterThanOrEqual(4) // recipient, city, district, address
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits the trimmed values when the form is valid', async () => {
    const onSubmit = vi.fn<(values: SaveAddressRequest) => Promise<void>>().mockResolvedValue(undefined)
    render(<AddressForm onSubmit={onSubmit} />)

    await userEvent.type(screen.getByLabelText('Recipient'), '  Ada Lovelace ')
    await userEvent.type(screen.getByLabelText('Phone'), '+90 555 123 4567')
    await userEvent.type(screen.getByLabelText('City'), 'Istanbul')
    await userEvent.type(screen.getByLabelText('District'), 'Kadikoy')
    await userEvent.type(screen.getByLabelText('Postal code'), '34710')
    await userEvent.type(screen.getByLabelText('Address'), 'Moda Cd. 1')
    await userEvent.click(screen.getByRole('button', { name: 'Save address' }))

    expect(onSubmit).toHaveBeenCalledTimes(1)
    expect(onSubmit.mock.calls[0]?.[0]).toMatchObject({ title: 'Home', fullName: 'Ada Lovelace', postalCode: '34710' })
  })
})
