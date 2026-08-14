import { useEffect, useRef } from 'react'
import { AnimatePresence, motion } from 'motion/react'
import { X } from 'lucide-react'
import { cn } from '@/lib/utils'

type ModalProps = {
  open: boolean
  onClose: () => void
  title: string
  description?: string
  children: React.ReactNode
  className?: string

  dismissable?: boolean
}

export function Modal({
  open,
  onClose,
  title,
  description,
  children,
  className,
  dismissable = true,
}: ModalProps) {
  const panelRef = useRef<HTMLDivElement>(null)
  const latest = useRef({ onClose, dismissable })

  useEffect(() => {
    latest.current = { onClose, dismissable }
  })

  useEffect(() => {
    if (!open) return

    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && latest.current.dismissable) {
        latest.current.onClose()
        return
      }

      if (event.key !== 'Tab' || !panelRef.current) return

      const focusable = panelRef.current.querySelectorAll<HTMLElement>(
        'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled]), [tabindex]:not([tabindex="-1"])',
      )

      if (focusable.length === 0) return

      const first = focusable[0]
      const last = focusable[focusable.length - 1]

      if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault()
        first.focus()
      } else if (event.shiftKey && document.activeElement === first) {
        event.preventDefault()
        last.focus()
      }
    }

    document.addEventListener('keydown', onKeyDown)
    document.body.style.overflow = 'hidden'

    const timer = window.setTimeout(() => {
      const panel = panelRef.current
      if (!panel) return

      const target =
        panel.querySelector<HTMLElement>('input:not([type="hidden"]), textarea') ??
        panel.querySelector<HTMLElement>('button:not([aria-label="Close"])')

      target?.focus()
    }, 60)

    return () => {
      document.removeEventListener('keydown', onKeyDown)
      document.body.style.overflow = ''
      window.clearTimeout(timer)
    }
  }, [open])

  return (
    <AnimatePresence>
      {open && (
        <div className="fixed inset-0 z-70 flex items-end justify-center sm:items-center">
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            transition={{ duration: 0.18 }}
            onClick={() => dismissable && onClose()}
            className="absolute inset-0 bg-overlay backdrop-blur-sm"
          />

          <motion.div
            ref={panelRef}
            role="dialog"
            aria-modal="true"
            aria-labelledby="modal-title"
            initial={{ opacity: 0, y: 24, scale: 0.99 }}
            animate={{ opacity: 1, y: 0, scale: 1 }}
            exit={{ opacity: 0, y: 12, scale: 0.99 }}
            transition={{ duration: 0.26, ease: [0.22, 1, 0.36, 1] }}
            className={cn(
              'relative z-10 flex max-h-[92dvh] w-full flex-col overflow-hidden border border-border bg-surface',
              'rounded-t-2xl sm:max-w-lg sm:rounded-2xl',
              'shadow-2xl shadow-black/10 dark:shadow-black/50',
              className,
            )}
          >
            <div className="flex shrink-0 items-start justify-between gap-4 border-b border-border p-5">
              <div className="min-w-0">
                <h2 id="modal-title" className="text-base font-semibold tracking-tight">
                  {title}
                </h2>
                {description && (
                  <p className="mt-1 text-[13px] leading-relaxed text-text-muted text-pretty">
                    {description}
                  </p>
                )}
              </div>
              {dismissable && (
                <button
                  onClick={onClose}
                  aria-label="Close"
                  className="-mr-1 -mt-1 shrink-0 rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-elevated hover:text-text"
                >
                  <X className="size-4" />
                </button>
              )}
            </div>

            <div className="min-h-0 flex-1 overflow-y-auto p-5">{children}</div>
          </motion.div>
        </div>
      )}
    </AnimatePresence>
  )
}
