import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ReviewForm } from './ReviewForm'

describe('ReviewForm', () => {
  it('requires a star rating and a meaningful comment', async () => {
    const onSubmit = vi.fn()
    render(<ReviewForm onSubmit={onSubmit} onCancel={vi.fn()} />)

    await userEvent.type(screen.getByLabelText('Your review'), 'Too short')
    await userEvent.click(screen.getByRole('button', { name: 'Submit review' }))

    expect(await screen.findByText('Choose a star rating.')).toBeInTheDocument()
    expect(screen.getByText(/at least 10 characters/)).toBeInTheDocument()
    expect(onSubmit).not.toHaveBeenCalled()
  })

  it('submits the rating, an empty headline as null and the comment', async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined)
    render(<ReviewForm onSubmit={onSubmit} onCancel={vi.fn()} />)

    await userEvent.click(screen.getByRole('radio', { name: '4 stars' }))
    await userEvent.type(screen.getByLabelText('Your review'), 'Comfortable and the battery lasts for weeks.')
    await userEvent.click(screen.getByRole('button', { name: 'Submit review' }))

    expect(onSubmit).toHaveBeenCalledWith({ rating: 4, title: null, comment: 'Comfortable and the battery lasts for weeks.' })
  })

  it('shows the error returned by the server', async () => {
    render(<ReviewForm onSubmit={vi.fn().mockRejectedValue(new Error('You have already reviewed this product.'))} onCancel={vi.fn()} />)

    await userEvent.click(screen.getByRole('radio', { name: '5 stars' }))
    await userEvent.type(screen.getByLabelText('Your review'), 'Great product, works perfectly.')
    await userEvent.click(screen.getByRole('button', { name: 'Submit review' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('You have already reviewed this product.')
  })
})
