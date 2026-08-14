import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Cloud, ExternalLink, HardDriveDownload, Plug, Trash2 } from 'lucide-react'
import { api, ApiError, type LocalRuntime } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Input, Select } from '@/components/ui/Input'
import { Badge, Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

export function LocalLlmCard({ hasHostedKey }: { hasHostedKey: boolean }) {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [runtime, setRuntime] = useState<LocalRuntime>('Ollama')
  const [baseUrl, setBaseUrl] = useState('')
  const [model, setModel] = useState('')
  const [models, setModels] = useState<string[]>([])

  const { data: runtimes } = useQuery({
    queryKey: ['local-runtimes'],
    queryFn: api.listLocalRuntimes,
    staleTime: Infinity,
  })

  const { data: settings } = useQuery({
    queryKey: ['local-llm'],
    queryFn: api.getLocalLlm,
  })

  const selected = runtimes?.find((option) => option.runtime === runtime)

  useEffect(() => {
    if (settings?.runtime) setRuntime(settings.runtime)
    if (settings?.baseUrl) setBaseUrl(settings.baseUrl)
    if (settings?.model) setModel(settings.model)
  }, [settings?.runtime, settings?.baseUrl, settings?.model])

  useEffect(() => {
    if (!baseUrl && selected) setBaseUrl(selected.defaultBaseUrl)
  }, [selected, baseUrl])

  const refresh = () => queryClient.invalidateQueries({ queryKey: ['local-llm'] })

  const probe = useMutation({
    mutationFn: () => api.probeLocalLlm(runtime, baseUrl.trim()),
    onSuccess: (found) => {
      setModels(found)

      if (!found.includes(model)) setModel(found[0] ?? '')

      toast({ tone: 'success', title: `Found ${found.length} models` })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not connect',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const save = useMutation({
    mutationFn: () => api.saveLocalLlm(runtime, baseUrl.trim(), model),
    onSuccess: async () => {
      await refresh()
      toast({ tone: 'success', title: 'Local model saved' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not save',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const setMode = useMutation({
    mutationFn: (useLocal: boolean) => api.setLocalLlmMode(useLocal),
    onSuccess: async (next) => {
      await refresh()
      await queryClient.invalidateQueries({ queryKey: ['api-key'] })
      toast({
        tone: 'success',
        title: next.useLocalLlm ? 'Running on your machine' : 'Back to the hosted provider',
      })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not switch',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const remove = useMutation({
    mutationFn: api.deleteLocalLlm,
    onSuccess: async () => {
      setModels([])
      await refresh()
      toast({ tone: 'info', title: 'Local model removed' })
    },
  })

  const configured = Boolean(settings?.baseUrl && settings?.model)
  const active = settings?.useLocalLlm ?? false

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 className="text-[15px] font-medium">Run models on your machine</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            Ollama, LM Studio and Bionic all speak the same API. Point Codemply at one and there
            are no quotas, no per-token cost, and nothing leaves your computer.
          </p>
        </div>
        <HardDriveDownload className="size-4 shrink-0 text-text-subtle" />
      </div>

      {configured && (
        <div className="mt-5 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border bg-bg px-3.5 py-3">
          <div className="min-w-0">
            <p className="flex items-center gap-2 text-[13px] font-medium">
              <span className="truncate font-mono">{settings!.model}</span>
              <Badge tone={active ? 'success' : 'neutral'}>
                {active ? 'In use' : 'Saved'}
              </Badge>
            </p>
            <p className="truncate font-mono text-[12px] text-text-subtle">{settings!.baseUrl}</p>
          </div>

          <Button
            variant="ghost"
            size="sm"
            loading={remove.isPending}
            onClick={() => remove.mutate()}
            className="text-danger hover:bg-danger-soft hover:text-danger"
          >
            <Trash2 className="size-3.5" />
          </Button>
        </div>
      )}

      {configured && (
        <div className="mt-3 grid gap-2 sm:grid-cols-2">
          <button
            type="button"
            aria-pressed={!active}
            disabled={setMode.isPending || !hasHostedKey}
            onClick={() => setMode.mutate(false)}
            className={cn(
              'flex items-center gap-2 rounded-xl border px-3.5 py-2.5 text-left transition-all duration-150',
              !active
                ? 'border-accent bg-accent-soft/30 ring-4 ring-accent/12'
                : 'border-border bg-surface hover:border-border-strong',
              !hasHostedKey && 'cursor-not-allowed opacity-50',
            )}
          >
            <Cloud className="size-4 shrink-0 text-text-subtle" />
            <span className="min-w-0">
              <span className="block text-[13px] font-medium">Hosted</span>
              <span className="block text-[12px] text-text-muted">
                {hasHostedKey ? 'Your API key' : 'No key saved'}
              </span>
            </span>
          </button>

          <button
            type="button"
            aria-pressed={active}
            disabled={setMode.isPending}
            onClick={() => setMode.mutate(true)}
            className={cn(
              'flex items-center gap-2 rounded-xl border px-3.5 py-2.5 text-left transition-all duration-150',
              active
                ? 'border-accent bg-accent-soft/30 ring-4 ring-accent/12'
                : 'border-border bg-surface hover:border-border-strong',
            )}
          >
            <HardDriveDownload className="size-4 shrink-0 text-text-subtle" />
            <span className="min-w-0">
              <span className="block text-[13px] font-medium">On my machine</span>
              <span className="block text-[12px] text-text-muted">Offline, no quota</span>
            </span>
          </button>
        </div>
      )}

      <div className="mt-5 space-y-4">
        <Select
          label="What are you running?"
          value={runtime}
          onChange={(event) => {
            const next = event.target.value as LocalRuntime

            setRuntime(next)
            setModels([])
            setBaseUrl(
              runtimes?.find((option) => option.runtime === next)?.defaultBaseUrl ?? '',
            )
          }}
        >
          {runtimes?.map((option) => (
            <option key={option.runtime} value={option.runtime}>
              {option.displayName}
            </option>
          ))}
        </Select>

        <Input
          label="Address"
          spellCheck={false}
          className="font-mono text-[13px]"
          hint={selected?.hint}
          value={baseUrl}
          onChange={(event) => setBaseUrl(event.target.value)}
        />

        {models.length > 0 ? (
          <Select
            label="Model"
            value={model}
            onChange={(event) => setModel(event.target.value)}
            className="font-mono text-[13px]"
          >
            {models.map((option) => (
              <option key={option} value={option}>
                {option}
              </option>
            ))}
          </Select>
        ) : null}

        <div className="flex flex-wrap gap-2">
          <Button
            variant="secondary"
            size="sm"
            loading={probe.isPending}
            disabled={baseUrl.trim().length === 0}
            onClick={() => probe.mutate()}
          >
            <Plug className="size-3.5" />
            Connect
          </Button>

          {models.length > 0 && (
            <Button size="sm" loading={save.isPending} disabled={!model} onClick={() => save.mutate()}>
              Save
            </Button>
          )}
        </div>

        {runtime === 'Ollama' && (
          <a
            href="https://ollama.com/download"
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 text-[12px] text-text-muted underline-offset-4 hover:text-accent hover:underline"
          >
            Install Ollama
            <ExternalLink className="size-3" />
          </a>
        )}
      </div>
    </Card>
  )
}
