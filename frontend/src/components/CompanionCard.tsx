import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Check, Copy, HardDrive, Laptop, Trash2 } from 'lucide-react'
import { api, ApiError } from '@/lib/api'
import { relativeTime } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Badge, Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

export function CompanionCard() {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [copied, setCopied] = useState(false)

  const { data: devices } = useQuery({
    queryKey: ['companion-devices'],
    queryFn: api.listDevices,
    refetchInterval: 15_000,
  })

  const pair = useMutation({
    mutationFn: api.createPairingCode,
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not create a pairing code',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const unpair = useMutation({
    mutationFn: api.unpairDevice,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['companion-devices'] })
      toast({ tone: 'info', title: 'Companion unpaired' })
    },
  })

  const copy = async (code: string) => {
    await navigator.clipboard.writeText(code)
    setCopied(true)
    window.setTimeout(() => setCopied(false), 1500)
  }

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 className="text-[15px] font-medium">Companion agent</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            Runs on your machine and watches the folder you build in. Your code stays local — only
            the diff for the task you finished is ever sent, and only when you press “I'm done”.
          </p>
        </div>
        <HardDrive className="size-4 shrink-0 text-text-subtle" />
      </div>

      {devices && devices.length > 0 && (
        <ul className="mt-5 space-y-2">
          {devices.map((device) => (
            <li
              key={device.id}
              className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border bg-bg px-3.5 py-3"
            >
              <div className="flex min-w-0 items-center gap-2.5">
                <Laptop className="size-4 shrink-0 text-text-subtle" />
                <div className="min-w-0">
                  <p className="flex items-center gap-2 text-[13px] font-medium">
                    <span className="truncate">{device.name}</span>
                    <Badge tone={device.online ? 'success' : 'neutral'}>
                      {device.online ? 'Online' : 'Offline'}
                    </Badge>
                  </p>
                  <p className="truncate text-[12px] text-text-subtle">
                    {device.watchedPath ??
                      (device.lastSeenAt
                        ? `Last seen ${relativeTime(device.lastSeenAt)}`
                        : 'No folder yet')}
                  </p>
                </div>
              </div>
              <Button
                variant="ghost"
                size="sm"
                onClick={() => unpair.mutate(device.id)}
                className="text-danger hover:bg-danger-soft hover:text-danger"
              >
                <Trash2 className="size-3.5" />
              </Button>
            </li>
          ))}
        </ul>
      )}

      {pair.data ? (
        <div className="mt-5 rounded-xl border border-accent/40 bg-accent-soft/25 p-4">
          <p className="text-[12px] text-text-muted">
            Run the companion, then enter this code. It expires{' '}
            {relativeTime(pair.data.expiresAt)}.
          </p>
          <div className="mt-3 flex items-center gap-2">
            <code className="flex-1 rounded-lg border border-border bg-surface px-3 py-2 text-center font-mono text-lg tracking-[0.3em]">
              {pair.data.code}
            </code>
            <Button variant="secondary" onClick={() => copy(pair.data.code)}>
              {copied ? <Check className="size-4" /> : <Copy className="size-4" />}
            </Button>
          </div>
          <pre className="mt-3 overflow-x-auto rounded-lg border border-border bg-bg px-3 py-2 text-[12px]">
            dotnet run --project companion-agent/Codemply.CompanionAgent
          </pre>
        </div>
      ) : (
        <Button
          variant="secondary"
          className="mt-5 w-full"
          loading={pair.isPending}
          onClick={() => pair.mutate()}
        >
          Pair a machine
        </Button>
      )}
    </Card>
  )
}
