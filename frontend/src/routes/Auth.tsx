import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { motion } from 'motion/react'
import { ArrowLeft } from 'lucide-react'
import { ApiError } from '@/lib/api'
import { useAuth } from '@/lib/auth'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Logo } from '@/components/layout/AppShell'

type Mode = 'signin' | 'signup'

const copy: Record<Mode, { title: string; subtitle: string; cta: string }> = {
  signin: {
    title: 'Welcome back',
    subtitle: 'Pick up where you left off.',
    cta: 'Sign in',
  },
  signup: {
    title: 'Create your account',
    subtitle: 'One minute to your first roadmap.',
    cta: 'Create account',
  },
}

function AuthForm({ mode }: { mode: Mode }) {
  const { signIn, signUp } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string>()
  const [submitting, setSubmitting] = useState(false)

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault()
    setError(undefined)
    setSubmitting(true)

    try {
      await (mode === 'signin' ? signIn(email, password) : signUp(email, password))

      const from = (location.state as { from?: string } | null)?.from
      navigate(from ?? '/app', { replace: true })
    } catch (caught) {
      setError(
        caught instanceof ApiError ? caught.message : 'Something went wrong. Please try again.',
      )
      setSubmitting(false)
    }
  }

  const { title, subtitle, cta } = copy[mode]

  return (
    <div className="flex min-h-dvh flex-col bg-bg">
      <header className="px-5 py-5 sm:px-8">
        <Link
          to="/"
          className="inline-flex items-center gap-2 text-sm text-text-muted transition-colors hover:text-text"
        >
          <ArrowLeft className="size-4" />
          Back
        </Link>
      </header>

      <main className="flex flex-1 items-center justify-center px-5 pb-16">
        <motion.div
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.4, ease: [0.22, 1, 0.36, 1] }}
          className="w-full max-w-sm"
        >
          <div className="mb-8 flex flex-col items-center text-center">
            <Logo className="size-10" />
            <h1 className="mt-5 text-2xl font-semibold tracking-tight">{title}</h1>
            <p className="mt-1.5 text-sm text-text-muted">{subtitle}</p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-4" noValidate>
            <Input
              type="email"
              label="Email"
              autoComplete="email"
              placeholder="you@example.com"
              required
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />

            <Input
              type="password"
              label="Password"
              autoComplete={mode === 'signin' ? 'current-password' : 'new-password'}
              placeholder="••••••••••••"
              required
              minLength={mode === 'signup' ? 12 : undefined}
              hint={mode === 'signup' ? 'At least 12 characters.' : undefined}
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />

            {error && (
              <div
                role="alert"
                className="rounded-xl border border-danger/25 bg-danger-soft px-3.5 py-3 text-[13px] text-danger"
              >
                {error}
              </div>
            )}

            <Button type="submit" size="lg" loading={submitting} className="w-full">
              {cta}
            </Button>
          </form>

          <p className="mt-6 text-center text-sm text-text-muted">
            {mode === 'signin' ? (
              <>
                No account yet?{' '}
                <Link to="/signup" className="font-medium text-text underline underline-offset-4">
                  Create one
                </Link>
              </>
            ) : (
              <>
                Already have one?{' '}
                <Link to="/signin" className="font-medium text-text underline underline-offset-4">
                  Sign in
                </Link>
              </>
            )}
          </p>
        </motion.div>
      </main>
    </div>
  )
}

export function SignIn() {
  return <AuthForm mode="signin" />
}

export function SignUp() {
  return <AuthForm mode="signup" />
}
