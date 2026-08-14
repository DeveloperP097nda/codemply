import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import { Check, Eye, EyeOff, KeyRound, Pencil, Plus, Trash2, X } from 'lucide-react'
import { api, ApiError, type ApiKeyRecord, type LlmProvider } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Badge, Card, Skeleton } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'
import { ModelField } from '@/components/ModelField'
import { ProviderKeyLink, ProviderPicker, useProviders } from '@/components/ProviderPicker'

export function ApiKeysCard() {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [adding, setAdding] = useState(false)
  const [editing, setEditing] = useState<ApiKeyRecord | null>(null)

  const { data: keys, isPending } = useQuery({
    queryKey: ['api-keys'],
    queryFn: api.listApiKeys,
  })

  const refresh = async () => {
    await queryClient.invalidateQueries({ queryKey: ['api-keys'] })
    await queryClient.invalidateQueries({ queryKey: ['local-llm'] })
  }

  const activate = useMutation({
    mutationFn: api.activateApiKey,
    onSuccess: async () => {
      await refresh()
      toast({ tone: 'success', title: 'Switched key' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not switch',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const remove = useMutation({
    mutationFn: api.deleteApiKey,
    onSuccess: async () => {
      await refresh()
      toast({ tone: 'info', title: 'Key removed' })
    },
  })

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 className="text-[15px] font-medium">API keys</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            Keep as many as you like, including several for the same provider. The one you pick
            here is what every session runs on.
          </p>
        </div>
        <KeyRound className="size-4 shrink-0 text-text-subtle" />
      </div>

      <div className="mt-5 space-y-2">
        {isPending ? (
          <>
            <Skeleton className="h-16 w-full" />
            <Skeleton className="h-16 w-full" />
          </>
        ) : keys?.length ? (
          keys.map((key) => (
            <KeyRow
              key={key.id}
              record={key}
              busy={activate.isPending || remove.isPending}
              onActivate={() => activate.mutate(key.id)}
              onEdit={() => setEditing(key)}
              onDelete={() => remove.mutate(key.id)}
            />
          ))
        ) : (
          <p className="rounded-xl border border-warning/25 bg-warning/10 px-3.5 py-3 text-[13px] text-warning">
            No keys yet. The tutor will not run until you add one, or set up a local model below.
          </p>
        )}
      </div>

      <AnimatePresence initial={false}>
        {adding && (
          <motion.div
            initial={{ height: 0, opacity: 0 }}
            animate={{ height: 'auto', opacity: 1 }}
            exit={{ height: 0, opacity: 0 }}
            transition={{ duration: 0.22, ease: [0.22, 1, 0.36, 1] }}
            className="overflow-hidden"
          >
            <AddKeyForm
              onDone={async () => {
                setAdding(false)
                await refresh()
              }}
              onCancel={() => setAdding(false)}
            />
          </motion.div>
        )}
      </AnimatePresence>

      {!adding && (
        <Button variant="secondary" className="mt-4 w-full" onClick={() => setAdding(true)}>
          <Plus className="size-4" />
          Add a key
        </Button>
      )}

      {editing && (
        <EditKeyDialog
          record={editing}
          onClose={() => setEditing(null)}
          onSaved={async () => {
            setEditing(null)
            await refresh()
          }}
        />
      )}
    </Card>
  )
}

function KeyRow({
  record,
  busy,
  onActivate,
  onEdit,
  onDelete,
}: {
  record: ApiKeyRecord
  busy: boolean
  onActivate: () => void
  onEdit: () => void
  onDelete: () => void
}) {
  return (
    <div
      className={cn(
        'flex flex-wrap items-center justify-between gap-3 rounded-xl border px-3.5 py-3 transition-colors',
        record.isActive
          ? 'border-accent bg-accent-soft/25 ring-4 ring-accent/10'
          : 'border-border bg-bg',
      )}
    >
      <button
        type="button"
        disabled={busy || record.isActive}
        onClick={onActivate}
        className="flex min-w-0 flex-1 items-center gap-2.5 text-left disabled:cursor-default"
      >
        <span
          className={cn(
            'grid size-4 shrink-0 place-items-center rounded-full border',
            record.isActive ? 'border-transparent bg-accent text-accent-fg' : 'border-border-strong',
          )}
        >
          {record.isActive && <Check className="size-2.5" strokeWidth={4} />}
        </span>

        <span className="min-w-0">
          <span className="flex flex-wrap items-center gap-2">
            <span className="truncate text-[13px] font-medium">{record.label}</span>
            <Badge tone={record.isActive ? 'accent' : 'neutral'}>{record.provider}</Badge>
          </span>
          <span className="block truncate font-mono text-[12px] text-text-subtle">
            {record.hint || '••••'}
            {record.model && ` · ${record.model}`}
          </span>
        </span>
      </button>

      <div className="flex shrink-0 items-center gap-1">
        <button
          type="button"
          onClick={onEdit}
          aria-label={`Edit ${record.label}`}
          className="rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-elevated hover:text-text"
        >
          <Pencil className="size-3.5" />
        </button>
        <button
          type="button"
          onClick={onDelete}
          aria-label={`Delete ${record.label}`}
          className="rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-danger-soft hover:text-danger"
        >
          <Trash2 className="size-3.5" />
        </button>
      </div>
    </div>
  )
}

function AddKeyForm({ onDone, onCancel }: { onDone: () => void; onCancel: () => void }) {
  const toast = useToast()

  const { data: providers, isPending: loadingProviders } = useProviders()

  const [provider, setProvider] = useState<LlmProvider>('Gemini')
  const [apiKey, setApiKey] = useState('')
  const [label, setLabel] = useState('')
  const [model, setModel] = useState('')
  const [revealed, setRevealed] = useState(false)

  const selected = providers?.find((option) => option.provider === provider)

  const save = useMutation({
    mutationFn: () => api.addApiKey(provider, apiKey.trim(), label, model),
    onSuccess: () => {
      toast({ tone: 'success', title: 'Key added' })
      onDone()
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not add that key',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  return (
    <form
      className="mt-4 space-y-4 rounded-xl border border-border bg-bg p-4"
      onSubmit={(event) => {
        event.preventDefault()
        save.mutate()
      }}
    >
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
          label="Key"
          type={revealed ? 'text' : 'password'}
          autoComplete="off"
          spellCheck={false}
          placeholder="Paste your key"
          minLength={20}
          className="pr-11 font-mono text-[13px]"
          value={apiKey}
          onChange={(event) => setApiKey(event.target.value)}
        />
        <button
          type="button"
          onClick={() => setRevealed((current) => !current)}
          aria-label={revealed ? 'Hide key' : 'Show key'}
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

      <Input
        label="Name it (optional)"
        placeholder={selected?.displayName ?? ''}
        hint="Helps when you have more than one key for the same provider."
        value={label}
        onChange={(event) => setLabel(event.target.value)}
      />

      <ProviderKeyLink option={selected} />

      <div className="flex gap-2">
        <Button type="button" variant="secondary" onClick={onCancel}>
          <X className="size-4" />
        </Button>
        <Button
          type="submit"
          className="flex-1"
          loading={save.isPending}
          disabled={apiKey.trim().length < 20}
        >
          Save key
        </Button>
      </div>
    </form>
  )
}

function EditKeyDialog({
  record,
  onClose,
  onSaved,
}: {
  record: ApiKeyRecord
  onClose: () => void
  onSaved: () => void
}) {
  const toast = useToast()

  const [label, setLabel] = useState(record.label)
  const [apiKey, setApiKey] = useState('')
  const [model, setModel] = useState(record.model ?? '')

  const save = useMutation({
    mutationFn: () => api.editApiKey(record.id, { label, apiKey, model }),
    onSuccess: () => {
      toast({ tone: 'success', title: 'Key updated' })
      onSaved()
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not update that key',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  return (
    <div className="mt-4 space-y-4 rounded-xl border border-accent/40 bg-accent-soft/15 p-4">
      <p className="text-[13px] font-medium">Editing {record.provider} key</p>

      <Input label="Name" value={label} onChange={(event) => setLabel(event.target.value)} />

      <Input
        label="Replace the key (optional)"
        type="password"
        autoComplete="off"
        spellCheck={false}
        placeholder="Leave blank to keep the current one"
        className="font-mono text-[13px]"
        value={apiKey}
        onChange={(event) => setApiKey(event.target.value)}
      />

      <ModelField
        value={model}
        onChange={setModel}
        provider={record.provider as LlmProvider}
        apiKey={apiKey}
        defaultModel={record.model ?? undefined}
        savedModel={record.model}
      />

      <div className="flex gap-2">
        <Button type="button" variant="secondary" onClick={onClose}>
          Cancel
        </Button>
        <Button className="flex-1" loading={save.isPending} onClick={() => save.mutate()}>
          Save changes
        </Button>
      </div>
    </div>
  )
}
