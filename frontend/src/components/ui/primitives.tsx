import { cn } from '@/lib/utils'

export function Card({ className, ...props }: React.ComponentPropsWithoutRef<'div'>) {
  return (
    <div
      className={cn('rounded-card border border-border bg-surface', className)}
      {...props}
    />
  )
}

type BadgeTone = 'neutral' | 'accent' | 'success' | 'warning' | 'danger'

const badgeTones: Record<BadgeTone, string> = {
  neutral: 'bg-elevated text-text-muted border-border',
  accent: 'bg-accent-soft text-accent-fg border-transparent dark:text-text',
  success: 'bg-success/12 text-success border-success/20',
  warning: 'bg-warning/12 text-warning border-warning/20',
  danger: 'bg-danger-soft text-danger border-danger/20',
}

export function Badge({
  tone = 'neutral',
  className,
  ...props
}: React.ComponentPropsWithoutRef<'span'> & { tone?: BadgeTone }) {
  return (
    <span
      className={cn(
        'inline-flex items-center gap-1 rounded-md border px-2 py-0.5 text-[11px] font-medium tracking-wide',
        badgeTones[tone],
        className,
      )}
      {...props}
    />
  )
}

export function Skeleton({ className }: { className?: string }) {
  return (
    <div className={cn('relative overflow-hidden rounded-lg bg-elevated', className)}>
      <div
        className="absolute inset-0 -translate-x-full bg-gradient-to-r from-transparent via-border to-transparent"
        style={{ animation: 'shimmer 1.8s infinite' }}
      />
    </div>
  )
}

export function ProgressBar({
  value,
  total,
  className,
}: {
  value: number
  total: number
  className?: string
}) {
  const percent = total === 0 ? 0 : Math.round((value / total) * 100)

  return (
    <div
      role="progressbar"
      aria-valuenow={value}
      aria-valuemin={0}
      aria-valuemax={total}
      aria-label={`${value} of ${total} topics complete`}
      className={cn('h-1.5 w-full overflow-hidden rounded-full bg-elevated', className)}
    >
      <div
        className="h-full rounded-full bg-accent transition-[width] duration-500 ease-[var(--ease-out-quint)]"
        style={{ width: `${percent}%` }}
      />
    </div>
  )
}

export function EmptyState({
  icon,
  title,
  description,
  action,
}: {
  icon?: React.ReactNode
  title: string
  description?: string
  action?: React.ReactNode
}) {
  return (
    <div className="flex flex-col items-center justify-center px-6 py-16 text-center">
      {icon && (
        <div className="mb-4 grid size-12 place-items-center rounded-2xl border border-border bg-elevated text-text-subtle">
          {icon}
        </div>
      )}
      <h3 className="text-base font-medium text-text">{title}</h3>
      {description && (
        <p className="mt-1.5 max-w-sm text-sm text-text-muted text-pretty">{description}</p>
      )}
      {action && <div className="mt-6">{action}</div>}
    </div>
  )
}

export function TypingDots({ className }: { className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-1', className)} aria-label="Tutor is typing">
      {[0, 1, 2].map((index) => (
        <span
          key={index}
          className="size-1.5 rounded-full bg-text-subtle"
          style={{ animation: `pulse-dot 1.4s ${index * 0.16}s infinite ease-in-out` }}
        />
      ))}
    </span>
  )
}
