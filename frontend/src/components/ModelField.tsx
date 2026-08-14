import { useEffect, useState } from 'react'
import { useMutation } from '@tanstack/react-query'
import { Download, RefreshCw } from 'lucide-react'
import { api, ApiError, type LlmProvider } from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Select } from '@/components/ui/Input'

export function ModelField({
  value,
  onChange,
  provider,
  apiKey,
  defaultModel,
  savedModel,
}: {
  value: string
  onChange: (model: string) => void
  provider: LlmProvider
  apiKey: string
  defaultModel?: string
  savedModel?: string | null
}) {
  const [models, setModels] = useState<string[]>([])

  const fetchModels = useMutation({
    mutationFn: () => api.listModels(provider, apiKey),
    onSuccess: (list) => {
      setModels(list)

      if (value && !list.includes(value)) onChange('')
    },
  })

  useEffect(() => {
    setModels([])
    fetchModels.reset()
  }, [provider])

  const canFetch = apiKey.trim().length >= 20 || Boolean(savedModel)

  return (
    <div className="space-y-2">
      {models.length > 0 ? (
        <Select
          label="Model"
          value={value}
          onChange={(event) => onChange(event.target.value)}
          hint={`${models.length} models available on this key.`}
          className="font-mono text-[13px]"
        >
          <option value="">Use the default{defaultModel ? ` (${defaultModel})` : ''}</option>
          {models.map((model) => (
            <option key={model} value={model}>
              {model}
            </option>
          ))}
        </Select>
      ) : (
        <div className="space-y-1.5">
          <span className="block text-[13px] font-medium text-text-muted">Model</span>
          <div className="rounded-xl border border-border bg-bg px-3.5 py-3">
            <p className="text-[13px] text-text-muted">
              Using the default
              {defaultModel && <span className="font-mono text-text"> {defaultModel}</span>}.
            </p>
            <p className="mt-1 text-[12px] text-text-subtle">
              Fetch the list to pick a different one.
            </p>
          </div>
        </div>
      )}

      <div className="flex flex-wrap items-center gap-2">
        <Button
          type="button"
          variant="secondary"
          size="sm"
          loading={fetchModels.isPending}
          disabled={!canFetch}
          onClick={() => fetchModels.mutate()}
        >
          {models.length > 0 ? (
            <RefreshCw className="size-3.5" />
          ) : (
            <Download className="size-3.5" />
          )}
          {models.length > 0 ? 'Refresh models' : 'Fetch available models'}
        </Button>

        {!canFetch && (
          <span className="text-[12px] text-text-subtle">Paste your key first.</span>
        )}
      </div>

      {fetchModels.isError && (
        <p role="alert" className="text-[13px] text-danger">
          {fetchModels.error instanceof ApiError
            ? fetchModels.error.message
            : 'Could not reach the provider.'}
        </p>
      )}
    </div>
  )
}
