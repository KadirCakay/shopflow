import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useLocation, useNavigate } from 'react-router'
import { ApiError } from '../../api/client'
import { Field } from '../../components/Field'
import { ErrorMessage } from '../../components/States'
import { useAuth } from './AuthContext'
import { AuthShell } from './AuthShell'

// Mirrors the server rules (RegisterRequestValidator) so most mistakes are caught before a round trip.
const schema = z.object({
  fullName: z.string().trim().min(1, 'Full name is required.').max(100),
  email: z.email('Enter a valid email address.'),
  password: z
    .string()
    .min(8, 'At least 8 characters.')
    .regex(/[A-Z]/, 'Must contain an uppercase letter.')
    .regex(/[a-z]/, 'Must contain a lowercase letter.')
    .regex(/[0-9]/, 'Must contain a digit.'),
})

type RegisterForm = z.infer<typeof schema>

export function RegisterPage() {
  const { register: registerUser } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RegisterForm>({ resolver: zodResolver(schema) })

  const onSubmit = handleSubmit(async (values) => {
    try {
      await registerUser(values)
      navigate(from, { replace: true })
    } catch (error) {
      // Show server-side field errors next to the matching input.
      if (error instanceof ApiError && Object.keys(error.fieldErrors).length > 0) {
        for (const [field, messages] of Object.entries(error.fieldErrors)) {
          const name = (['email', 'password', 'fullName'].includes(field) ? field : 'root') as keyof RegisterForm | 'root'
          setError(name, { message: messages.join(' ') })
        }
      } else {
        setError('root', { message: error instanceof Error ? error.message : 'Registration failed.' })
      }
    }
  })

  return (
    <AuthShell title="Create an account" subtitle="It takes less than a minute.">
      <form onSubmit={onSubmit} noValidate className="space-y-4">
        {errors.root?.message && <ErrorMessage error={new Error(errors.root.message)} />}
        <Field label="Full name" htmlFor="fullName" error={errors.fullName?.message}>
          <input id="fullName" autoComplete="name" className="input" {...register('fullName')} />
        </Field>
        <Field label="Email" htmlFor="email" error={errors.email?.message}>
          <input id="email" type="email" autoComplete="email" className="input" {...register('email')} />
        </Field>
        <Field label="Password" htmlFor="password" error={errors.password?.message}>
          <input id="password" type="password" autoComplete="new-password" className="input" {...register('password')} />
        </Field>
        <button type="submit" className="btn-accent h-11 w-full" disabled={isSubmitting}>
          {isSubmitting ? 'Creating account…' : 'Create account'}
        </button>
        <p className="text-center text-sm text-slate-600">
          Already have an account?{' '}
          <Link to="/login" state={location.state} className="font-medium text-brand-600 hover:underline">
            Sign in
          </Link>
        </p>
      </form>
    </AuthShell>
  )
}
