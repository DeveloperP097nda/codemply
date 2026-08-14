import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router'
import { AnimatePresence, motion } from 'motion/react'
import { LayoutDashboard, LogOut, Menu, Route as RouteIcon, Settings, Sparkles, X } from 'lucide-react'
import { useAuth } from '@/lib/auth'
import { cn, initialsFrom } from '@/lib/utils'
import { ThemeToggle } from '@/components/ThemeToggle'

const navigation = [
  { to: '/app', label: 'Dashboard', icon: LayoutDashboard, end: true },
  { to: '/app/roadmaps', label: 'Roadmaps', icon: RouteIcon, end: false },
  { to: '/app/settings', label: 'Settings', icon: Settings, end: false },
]

export function AppShell() {
  const [drawerOpen, setDrawerOpen] = useState(false)
  const { pathname } = useLocation()

  useEffect(() => setDrawerOpen(false), [pathname])

  useEffect(() => {
    document.body.style.overflow = drawerOpen ? 'hidden' : ''
    return () => {
      document.body.style.overflow = ''
    }
  }, [drawerOpen])

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => event.key === 'Escape' && setDrawerOpen(false)
    window.addEventListener('keydown', onKeyDown)
    return () => window.removeEventListener('keydown', onKeyDown)
  }, [])

  return (
    <div className="flex h-dvh overflow-hidden bg-bg">
      <aside className="hidden w-64 shrink-0 border-r border-border bg-surface lg:flex lg:flex-col">
        <SidebarContent />
      </aside>

      <AnimatePresence>
        {drawerOpen && (
          <>
            <motion.div
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
              transition={{ duration: 0.2 }}
              onClick={() => setDrawerOpen(false)}
              className="fixed inset-0 z-40 bg-overlay backdrop-blur-sm lg:hidden"
            />
            <motion.aside
              role="dialog"
              aria-modal="true"
              aria-label="Navigation"
              initial={{ x: '-100%' }}
              animate={{ x: 0 }}
              exit={{ x: '-100%' }}
              transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
              className="fixed inset-y-0 left-0 z-50 flex w-72 flex-col border-r border-border bg-surface lg:hidden"
            >
              <button
                onClick={() => setDrawerOpen(false)}
                aria-label="Close navigation"
                className="absolute right-3 top-3.5 rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-elevated hover:text-text"
              >
                <X className="size-4" />
              </button>
              <SidebarContent />
            </motion.aside>
          </>
        )}
      </AnimatePresence>

      <div className="flex min-w-0 flex-1 flex-col">
        <header className="flex h-14 shrink-0 items-center gap-3 border-b border-border bg-surface/80 px-4 backdrop-blur-xl lg:hidden">
          <button
            onClick={() => setDrawerOpen(true)}
            aria-label="Open navigation"
            aria-expanded={drawerOpen}
            className="-ml-1.5 rounded-lg p-2 text-text-muted transition-colors hover:bg-elevated hover:text-text"
          >
            <Menu className="size-5" />
          </button>
          <Link to="/app" className="flex items-center gap-2">
            <Logo className="size-6" />
            <span className="text-[15px] font-semibold tracking-tight">Codemply</span>
          </Link>
        </header>

        <main className="relative min-h-0 flex-1 overflow-hidden">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

function SidebarContent() {
  const { user, signOut } = useAuth()

  return (
    <>
      <div className="flex h-14 shrink-0 items-center gap-2.5 px-5">
        <Logo className="size-6" />
        <span className="text-[15px] font-semibold tracking-tight">Codemply</span>
      </div>

      <nav className="flex-1 space-y-0.5 px-3 py-3">
        {navigation.map(({ to, label, icon: Icon, end }) => (
          <NavLink
            key={to}
            to={to}
            end={end}
            className={({ isActive }) =>
              cn(
                'flex items-center gap-2.5 rounded-lg px-3 py-2 text-sm font-medium transition-colors duration-150',
                isActive
                  ? 'bg-elevated text-text'
                  : 'text-text-muted hover:bg-elevated/60 hover:text-text',
              )
            }
          >
            <Icon className="size-4 shrink-0" />
            {label}
          </NavLink>
        ))}
      </nav>

      <div className="shrink-0 space-y-3 border-t border-border p-3">
        <div className="flex items-center justify-between gap-2 px-1">
          <span className="text-[11px] font-medium uppercase tracking-wider text-text-subtle">
            Theme
          </span>
          <ThemeToggle />
        </div>

        <div className="flex items-center gap-2.5 rounded-lg px-1 py-1">
          <div className="grid size-8 shrink-0 place-items-center rounded-full bg-accent-soft text-[11px] font-semibold text-accent-fg dark:text-text">
            {user ? initialsFrom(user.email) : '··'}
          </div>
          <div className="min-w-0 flex-1">
            <p className="truncate text-[13px] font-medium text-text">{user?.email}</p>
            <p className="text-[11px] text-text-subtle">{user?.subscriptionTier} plan</p>
          </div>
          <button
            onClick={signOut}
            aria-label="Sign out"
            title="Sign out"
            className="rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-elevated hover:text-danger"
          >
            <LogOut className="size-4" />
          </button>
        </div>
      </div>
    </>
  )
}

export function Logo({ className }: { className?: string }) {
  return (
    <span
      className={cn(
        'grid place-items-center rounded-lg bg-accent text-accent-fg shadow-sm shadow-accent/30',
        className,
      )}
    >
      <Sparkles className="size-[62%]" strokeWidth={2.5} />
    </span>
  )
}
