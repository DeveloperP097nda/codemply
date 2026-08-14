import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { motion } from 'motion/react'
import { ArrowRight, Eye, EyeOff, KeyRound, Lock } from 'lucide-react'
import { api, ApiError, type LlmProvider, type LlmProviderOption } from '@/lib/api'
import { useAuth } from '@/lib/auth'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Logo } from '@/components/layout/AppShell'
import { ModelField } from '@/components/ModelField'
import { ProviderKeyLink, ProviderPicker, useProviders } from '@/components/ProviderPicker'

export function Onboarding() {
  const { user, refresh, signOut } = useAuth()
  const navigate = useNavigate()

  const { data: providers, isPending: loadingProviders } = useProviders()

  const [provider, setProvider] = useState<LlmProvider>('Gemini')
  const [model, setModel] = useState('')
  const [apiKey, setApiKey] = useState('')
  const [revealed, setRevealed] = useState(false)
  const [error, setError] = useState<string>()
  const [saving, setSaving] = useState(false)

  useEffect(() => {
    if (providers?.length) setProvider((current) => providers.some((p) => p.provider === current) ? current : providers[0].provider)
  }, [providers])

  const selected: LlmProviderOption | undefined = providers?.find((p) => p.provider === provider)

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault()
    setError(undefined)
    setSaving(true)

    try {
      await api.addApiKey(provider, apiKey.trim(), undefined, model)

      await refresh()
      navigate('/app', { replace: true })
    } catch (caught) {
      setError(caught instanceof ApiError ? caught.message : 'Could not save your key.')
      setSaving(false)
    }
  }

  return (
    <div className="flex min-h-dvh flex-col bg-bg">
      <header className="flex items-center justify-between px-5 py-5 sm:px-8">
        <div className="flex items-center gap-2.5">
          <Logo className="size-7" />
          <span className="text-[15px] font-semibold tracking-tight">Codemply</span>
        </div>
        <Button variant="ghost" size="sm" onClick={signOut}>
          Sign out
        </Button>
      </header>

      <main className="flex flex-1 items-center justify-center px-5 pb-16">
        <motion.div
          initial={{ opacity: 0, y: 12 }}
          animate={{ opacity: 1, y: 0 }}
          transition={{ duration: 0.4, ease: [0.22, 1, 0.36, 1] }}
          className="w-full max-w-lg"
        >
          <div className="mb-7">
            <div className="grid size-11 place-items-center rounded-2xl border border-border bg-surface">
              <KeyRound className="size-5 text-accent" />
            </div>
            <h1 className="mt-5 text-2xl font-semibold tracking-tight">Connect a model</h1>
            <p className="mt-2 text-sm leading-relaxed text-text-muted text-pretty">
              Codemply runs on your own key, so you keep control of spend and data. Two of these
              have free tiers — you do not need a paid plan to start.
            </p>
          </div>

          <form onSubmit={handleSubmit} className="space-y-5" noValidate>
            <fieldset>
              <legend className="mb-2 text-[13px] font-medium text-text-muted">Provider</legend>
              <ProviderPicker
                value={provider}
                options={providers}
                loading={loadingProviders}
                onChange={(next) => {
                  setProvider(next)

                  setModel('')
                }}
              />
            </fieldset>

            <div className="relative">
              <Input
                label="API key"
                type={revealed ? 'text' : 'password'}
                autoComplete="off"
                spellCheck={false}
                placeholder="Paste your key"
                required
                minLength={20}
                className="pr-11 font-mono text-[13px]"
                value={apiKey}
                onChange={(event) => setApiKey(event.target.value)}
              />
              <button
                type="button"
                onClick={() => setRevealed((current) => !current)}
                aria-label={revealed ? 'Hide API key' : 'Show API key'}
                className="absolute right-2 top-[30px] rounded-lg p-2 text-text-subtle transition-colors hover:text-text"
              >
                {revealed ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
              </button>
            </div>

            <ModelField
              value={model}
              onChange={setModel}
              provider={provider}
              apiKey={apiKey}
              defaultModel={selected?.defaultModel}
            />

            <ProviderKeyLink option={selected} />

            {error && (
              <div
                role="alert"
                className="rounded-xl border border-danger/25 bg-danger-soft px-3.5 py-3 text-[13px] text-danger"
              >
                {error}
              </div>
            )}

            <Button type="submit" size="lg" loading={saving} className="w-full">
              Continue
              <ArrowRight className="size-4" />
            </Button>
          </form>

          <p className="mt-5 flex items-start gap-2 text-[12px] leading-relaxed text-text-subtle">
            <Lock className="mt-0.5 size-3.5 shrink-0" />
            <span>
              Signed in as {user?.email}. Your key is encrypted before it is stored and is never
              returned by our API — only a masked hint like <code>sk-a…9f2c</code>.
            </span>
          </p>
        </motion.div>
      </main>
    </div>
  )
}
