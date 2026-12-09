import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { Link, useLocation, useNavigate } from 'react-router'
import { Field } from '../../components/Field'
import { ErrorMessage } from '../../components/States'
import { useAuth } from './AuthContext'

const schema = z.object({
  email: z.email('Enter a valid email address.'),
  password: z.string().min(1, 'Password is required.'),
})

type LoginForm = z.infer<typeof schema>

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({ resolver: zodResolver(schema) })

  const onSubmit = handleSubmit(async (values) => {
    try {
      const user = await login(values)
      navigate(user.roles.includes('Admin') && from === '/' ? '/admin' : from, { replace: true })
    } catch (error) {
      setError('root', { message: error instanceof Error ? error.message : 'Login failed.' })
    }
  })

  return (
    <div className="mx-auto max-w-md">
      <h1 className="mb-6 text-2xl font-bold">Sign in</h1>
      <form onSubmit={onSubmit} noValidate className="card space-y-4 p-6">
        {errors.root?.message && <ErrorMessage error={new Error(errors.root.message)} />}
        <Field label="Email" htmlFor="email" error={errors.email?.message}>
          <input id="email" type="email" autoComplete="email" className="input" {...register('email')} />
        </Field>
        <Field label="Password" htmlFor="password" error={errors.password?.message}>
          <input id="password" type="password" autoComplete="current-password" className="input" {...register('password')} />
        </Field>
        <button type="submit" className="btn-primary w-full" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in…' : 'Sign in'}
        </button>
        <p className="text-center text-sm text-slate-600">
          New here?{' '}
          <Link to="/register" state={location.state} className="font-medium text-brand-600 hover:underline">
            Create an account
          </Link>
        </p>
      </form>
      <p className="mt-4 rounded-lg bg-brand-50 p-3 text-xs text-slate-600">
        Demo accounts: <code>customer@shopflow.local</code> / <code>Customer123!</code> and <code>admin@shopflow.local</code> /{' '}
        <code>Admin12345!</code>
      </p>
    </div>
  )
}
