import { useQuery } from '@tanstack/react-query'
import { api } from '@/lib/api'
import { useAuth } from '@/lib/auth'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/primitives'
import { AccountCard } from '@/components/AccountCard'
import { ApiKeysCard } from '@/components/ApiKeysCard'
import { CompanionCard } from '@/components/CompanionCard'
import { LocalLlmCard } from '@/components/LocalLlmCard'
import { SpeechKeyCard } from '@/components/SpeechKeyCard'
import { ThemeToggle } from '@/components/ThemeToggle'

export function Settings() {
  const { user, signOut } = useAuth()

  const { data: keys } = useQuery({
    queryKey: ['api-keys'],
    queryFn: api.listApiKeys,
  })

  return (
    <div className="h-full overflow-y-auto">
      <div className="mx-auto max-w-3xl px-5 py-8 sm:px-8 sm:py-10">
        <header>
          <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">Settings</h1>
          <p className="mt-1.5 text-sm text-text-muted">
            Your account, the models you run on, and your machine.
          </p>
        </header>

        <div className="mt-8 space-y-4">
          <AccountCard email={user?.email} tier={user?.subscriptionTier} />

          <ApiKeysCard />

          <LocalLlmCard hasHostedKey={Boolean(keys?.length)} />

          <SpeechKeyCard />

          <CompanionCard />

          <Card className="flex items-center justify-between gap-4 p-5 sm:p-6">
            <div>
              <h2 className="text-[15px] font-medium">Appearance</h2>
              <p className="mt-1 text-[13px] text-text-muted">Follows your system by default.</p>
            </div>
            <ThemeToggle />
          </Card>

          <Card className="flex items-center justify-between gap-4 p-5 sm:p-6">
            <div>
              <h2 className="text-[15px] font-medium">Session</h2>
              <p className="mt-1 text-[13px] text-text-muted">Sign out on this device.</p>
            </div>
            <Button variant="secondary" onClick={signOut}>
              Sign out
            </Button>
          </Card>
        </div>
      </div>
    </div>
  )
}
