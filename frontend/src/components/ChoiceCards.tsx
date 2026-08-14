import { cn } from '@/lib/utils'

export type Choice<T extends string> = {
  value: T
  label: string
  description?: string
}

export function ChoiceCards<T extends string>({
  legend,
  value,
  choices,
  onChange,
  columns = 1,
}: {
  legend: string
  value: T
  choices: readonly Choice<T>[]
  onChange: (value: T) => void
  columns?: 1 | 2 | 3
}) {
  return (
    <fieldset>
      <legend className="mb-2 text-[13px] font-medium text-text-muted">{legend}</legend>

      <div
        className={cn(
          'grid gap-2',
          columns === 3 ? 'sm:grid-cols-3' : columns === 2 ? 'sm:grid-cols-2' : '',
        )}
      >
        {choices.map((choice) => {
          const selected = choice.value === value

          return (
            <button
              key={choice.value}
              type="button"
              aria-pressed={selected}
              onClick={() => onChange(choice.value)}
              className={cn(
                'rounded-xl border px-3.5 py-3 text-left transition-all duration-150',
                selected
                  ? 'border-accent bg-accent-soft/30 ring-4 ring-accent/12'
                  : 'border-border bg-surface hover:border-border-strong',
              )}
            >
              <span className="block text-[13px] font-medium">{choice.label}</span>
              {choice.description && (
                <span className="mt-0.5 block text-[12px] leading-relaxed text-text-muted text-pretty">
                  {choice.description}
                </span>
              )}
            </button>
          )
        })}
      </div>
    </fieldset>
  )
}
