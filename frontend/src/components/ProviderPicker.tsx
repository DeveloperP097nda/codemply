import { useQuery } from '@tanstack/react-query'
import { ExternalLink, Sparkles } from 'lucide-react'
import { api, type LlmProvider, type LlmProviderOption } from '@/lib/api'
import { Badge, Skeleton } from '@/components/ui/primitives'
import { cn } from '@/lib/utils'

export function useProviders() {
  return useQuery({
    queryKey: ['llm-providers'],
    queryFn: api.listProviders,

    staleTime: Infinity,
  })
}

export function ProviderPicker({
  value,
  onChange,
  options,
  loading,
}: {
  value: LlmProvider
  onChange: (provider: LlmProvider, option: LlmProviderOption) => void
  options?: LlmProviderOption[]
  loading?: boolean
}) {
  if (loading || !options) {
    return (
      <div className="grid gap-2 sm:grid-cols-2">
        {[0, 1, 2, 3].map((index) => (
          <Skeleton key={index} className="h-[68px]" />
        ))}
      </div>
    )
  }

  return (
    <div role="radiogroup" aria-label="Provider" className="grid gap-2 sm:grid-cols-2">
      {options.map((option) => {
        const selected = value === option.provider

        return (
          <button
            key={option.provider}
            type="button"
            role="radio"
            aria-checked={selected}
            onClick={() => onChange(option.provider, option)}
            className={cn(
              'rounded-xl border p-3 text-left transition-all duration-150',
              selected
                ? 'border-accent bg-accent-soft/40 ring-4 ring-accent/10'
                : 'border-border bg-surface hover:border-border-strong',
            )}
          >
            <span className="flex items-center justify-between gap-2">
              <span className="text-sm font-medium">{option.displayName}</span>
              {option.hasFreeTier && (
                <Badge tone="success">
                  <Sparkles className="size-2.5" />
                  Free tier
                </Badge>
              )}
            </span>
            <span className="mt-1 block text-[12px] leading-snug text-text-subtle text-pretty">
              {option.note}
            </span>
          </button>
        )
      })}
    </div>
  )
}

export function ProviderKeyLink({ option }: { option?: LlmProviderOption }) {
  if (!option) return null

  return (
    <a
      href={option.consoleUrl}
      target="_blank"
      rel="noreferrer noopener"
      className="inline-flex items-center gap-1.5 text-[13px] text-text-muted underline-offset-4 transition-colors hover:text-text hover:underline"
    >
      Get a free key from {option.displayName}
      <ExternalLink className="size-3.5" />
    </a>
  )
}
