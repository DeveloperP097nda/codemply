import { useCallback, useEffect, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import { Check, ChevronDown, Copy, KeyRound, RotateCw, Wand2 } from 'lucide-react'
import { api, ApiError } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Badge, Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

const UPPER = 'ABCDEFGHJKLMNPQRSTUVWXYZ'
const LOWER = 'abcdefghijkmnopqrstuvwxyz'
const DIGITS = '23456789'
const SYMBOLS = '!@#$%^&*-_=+?'

function generate(length: number) {
  const pools = [UPPER, LOWER, DIGITS, SYMBOLS]
  const all = pools.join('')

  const bytes = new Uint32Array(length)
  crypto.getRandomValues(bytes)

  const characters = pools.map((pool, index) => pool[bytes[index] % pool.length])

  for (let index = pools.length; index < length; index += 1) {
    characters.push(all[bytes[index] % all.length])
  }

  const order = new Uint32Array(characters.length)
  crypto.getRandomValues(order)

  for (let index = characters.length - 1; index > 0; index -= 1) {
    const swap = order[index] % (index + 1)

    ;[characters[index], characters[swap]] = [characters[swap], characters[index]]
  }

  return characters.join('')
}

export function AccountCard({
  email,
  tier,
}: {
  email?: string
  tier?: string
}) {
  const toast = useToast()

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [showGenerator, setShowGenerator] = useState(false)
  const [suggestion, setSuggestion] = useState('')
  const [copied, setCopied] = useState(false)

  const regenerate = useCallback(() => setSuggestion(generate(20)), [])

  useEffect(() => {
    if (showGenerator && !suggestion) regenerate()
  }, [showGenerator, suggestion, regenerate])

  const change = useMutation({
    mutationFn: () => api.changePassword(currentPassword, newPassword),
    onSuccess: () => {
      setCurrentPassword('')
      setNewPassword('')
      toast({ tone: 'success', title: 'Password changed' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not change your password',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const copy = async () => {
    await navigator.clipboard.writeText(suggestion)

    setCopied(true)
    window.setTimeout(() => setCopied(false), 1600)

    toast({
      tone: 'success',
      title: 'Copied to clipboard',
      description: 'Save it somewhere before you leave this page.',
    })
  }

  return (
    <Card className="p-5 sm:p-6">
      <h2 className="text-[15px] font-medium">Account</h2>

      <dl className="mt-4 space-y-3 text-sm">
        <div className="flex items-center justify-between gap-4">
          <dt className="text-text-muted">Email</dt>
          <dd className="truncate font-medium">{email}</dd>
        </div>
        <div className="flex items-center justify-between gap-4">
          <dt className="text-text-muted">Plan</dt>
          <dd>
            <Badge>{tier}</Badge>
          </dd>
        </div>
      </dl>

      <form
        className="mt-6 space-y-4 border-t border-border pt-5"
        onSubmit={(event) => {
          event.preventDefault()
          change.mutate()
        }}
      >
        <div className="flex items-center gap-2">
          <KeyRound className="size-3.5 text-text-subtle" />
          <h3 className="text-[13px] font-medium">Change password</h3>
        </div>

        <Input
          label="Current password"
          type="password"
          autoComplete="current-password"
          value={currentPassword}
          onChange={(event) => setCurrentPassword(event.target.value)}
        />

        <Input
          label="New password"
          type="password"
          autoComplete="new-password"
          minLength={12}
          hint="At least 12 characters."
          value={newPassword}
          onChange={(event) => setNewPassword(event.target.value)}
        />

        <Button
          type="submit"
          loading={change.isPending}
          disabled={currentPassword.length === 0 || newPassword.length < 12}
        >
          Update password
        </Button>
      </form>

      <div className="mt-5 border-t border-border pt-4">
        <button
          type="button"
          aria-expanded={showGenerator}
          onClick={() => setShowGenerator((open) => !open)}
          className="flex w-full items-center justify-between gap-3 text-left"
        >
          <span className="flex items-center gap-2 text-[13px] font-medium text-text-muted">
            <Wand2 className="size-3.5" />
            Strong password generator
          </span>
          <ChevronDown
            className={cn(
              'size-4 shrink-0 text-text-subtle transition-transform duration-200',
              showGenerator && 'rotate-180',
            )}
          />
        </button>

        <AnimatePresence initial={false}>
          {showGenerator && (
            <motion.div
              initial={{ height: 0, opacity: 0 }}
              animate={{ height: 'auto', opacity: 1 }}
              exit={{ height: 0, opacity: 0 }}
              transition={{ duration: 0.22, ease: [0.22, 1, 0.36, 1] }}
              className="overflow-hidden"
            >
              <div className="pt-3">
                <div className="flex items-center gap-2">
                  <code className="min-w-0 flex-1 truncate rounded-xl border border-border bg-bg px-3.5 py-2.5 font-mono text-[13px]">
                    {suggestion}
                  </code>

                  <Button
                    type="button"
                    variant="secondary"
                    size="icon"
                    aria-label="Copy password"
                    onClick={copy}
                  >
                    {copied ? <Check className="size-4 text-success" /> : <Copy className="size-4" />}
                  </Button>

                  <Button
                    type="button"
                    variant="secondary"
                    size="icon"
                    aria-label="Generate a new password"
                    onClick={regenerate}
                  >
                    <RotateCw className="size-4" />
                  </Button>
                </div>

                <div className="mt-2 flex items-center justify-between gap-3">
                  <p className="text-[12px] text-text-subtle">
                    20 characters, generated in your browser.
                  </p>
                  <button
                    type="button"
                    onClick={() => setNewPassword(suggestion)}
                    className="shrink-0 text-[12px] text-accent underline-offset-4 hover:underline"
                  >
                    Use this
                  </button>
                </div>
              </div>
            </motion.div>
          )}
        </AnimatePresence>
      </div>
    </Card>
  )
}
