import { useId } from 'react'
import { cn } from '@/lib/utils'

const fieldStyles =
  'w-full bg-surface border border-border rounded-xl px-3.5 text-sm text-text placeholder:text-text-subtle ' +
  'transition-colors duration-150 hover:border-border-strong ' +
  'focus:outline-none focus:border-accent focus:ring-4 focus:ring-accent/15 ' +
  'disabled:opacity-50 disabled:cursor-not-allowed'

type BaseProps = {
  label?: string
  error?: string
  hint?: string
}

export function Input({
  label,
  error,
  hint,
  className,
  id,
  ...props
}: BaseProps & React.ComponentPropsWithoutRef<'input'>) {
  const generatedId = useId()
  const fieldId = id ?? generatedId
  const describedBy = error ? `${fieldId}-error` : hint ? `${fieldId}-hint` : undefined

  return (
    <div className="space-y-1.5">
      {label && (
        <label htmlFor={fieldId} className="block text-[13px] font-medium text-text-muted">
          {label}
        </label>
      )}
      <input
        id={fieldId}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        className={cn(fieldStyles, 'h-11', error && 'border-danger focus:ring-danger/15', className)}
        {...props}
      />
      <FieldMessage id={fieldId} error={error} hint={hint} />
    </div>
  )
}

export function Textarea({
  label,
  error,
  hint,
  className,
  id,
  ...props
}: BaseProps & React.ComponentPropsWithoutRef<'textarea'>) {
  const generatedId = useId()
  const fieldId = id ?? generatedId
  const describedBy = error ? `${fieldId}-error` : hint ? `${fieldId}-hint` : undefined

  return (
    <div className="space-y-1.5">
      {label && (
        <label htmlFor={fieldId} className="block text-[13px] font-medium text-text-muted">
          {label}
        </label>
      )}
      <textarea
        id={fieldId}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        className={cn(
          fieldStyles,
          'py-3 leading-relaxed resize-y min-h-24',
          error && 'border-danger focus:ring-danger/15',
          className,
        )}
        {...props}
      />
      <FieldMessage id={fieldId} error={error} hint={hint} />
    </div>
  )
}

export function Select({
  label,
  error,
  hint,
  className,
  id,
  children,
  ...props
}: BaseProps & React.ComponentPropsWithoutRef<'select'>) {
  const generatedId = useId()
  const fieldId = id ?? generatedId
  const describedBy = error ? `${fieldId}-error` : hint ? `${fieldId}-hint` : undefined

  return (
    <div className="space-y-1.5">
      {label && (
        <label htmlFor={fieldId} className="block text-[13px] font-medium text-text-muted">
          {label}
        </label>
      )}
      <select
        id={fieldId}
        aria-invalid={error ? true : undefined}
        aria-describedby={describedBy}
        className={cn(
          fieldStyles,
          'h-11 appearance-none bg-[length:1rem] bg-[right_0.85rem_center] bg-no-repeat pr-10',
          "bg-[url('data:image/svg+xml;utf8,<svg xmlns=%22http://www.w3.org/2000/svg%22 viewBox=%220 0 24 24%22 fill=%22none%22 stroke=%22%23888%22 stroke-width=%222%22 stroke-linecap=%22round%22 stroke-linejoin=%22round%22><polyline points=%226 9 12 15 18 9%22/></svg>')]",
          error && 'border-danger focus:ring-danger/15',
          className,
        )}
        {...props}
      >
        {children}
      </select>
      <FieldMessage id={fieldId} error={error} hint={hint} />
    </div>
  )
}

function FieldMessage({ id, error, hint }: { id: string; error?: string; hint?: string }) {
  if (error) {
    return (

      <p id={`${id}-error`} role="alert" className="text-[13px] text-danger">
        {error}
      </p>
    )
  }

  if (hint) {
    return (
      <p id={`${id}-hint`} className="text-[13px] text-text-subtle">
        {hint}
      </p>
    )
  }

  return null
}
