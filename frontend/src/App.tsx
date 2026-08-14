import { lazy, Suspense } from 'react'
import { Navigate, Outlet, Route, Routes, useLocation } from 'react-router'
import { useAuth } from '@/lib/auth'
import { AppShell, Logo } from '@/components/layout/AppShell'
import { Landing } from '@/routes/Landing'
import { SignIn, SignUp } from '@/routes/Auth'

const Onboarding = lazy(() => import('@/routes/Onboarding').then((m) => ({ default: m.Onboarding })))
const Dashboard = lazy(() => import('@/routes/Dashboard').then((m) => ({ default: m.Dashboard })))
const Roadmaps = lazy(() => import('@/routes/Roadmaps').then((m) => ({ default: m.Roadmaps })))
const RoadmapDetail = lazy(() =>
  import('@/routes/RoadmapDetail').then((m) => ({ default: m.RoadmapDetail })),
)
const TopicChat = lazy(() => import('@/routes/TopicChat').then((m) => ({ default: m.TopicChat })))
const Settings = lazy(() => import('@/routes/Settings').then((m) => ({ default: m.Settings })))

function BootScreen() {
  return (
    <div className="grid h-dvh place-items-center bg-bg">
      <div className="flex flex-col items-center gap-4">
        <Logo className="size-10 animate-pulse" />
        <span className="text-sm text-text-subtle">Loading your workspace…</span>
      </div>
    </div>
  )
}

function RequireAuth() {
  const { user, loading } = useAuth()
  const location = useLocation()

  if (loading) return <BootScreen />

  if (!user) return <Navigate to="/signin" replace state={{ from: location.pathname }} />

  return <Outlet />
}

function RequireApiKey() {
  const { user } = useAuth()

  if (user && !user.hasApiKey) return <Navigate to="/onboarding" replace />

  return <Outlet />
}

function RedirectIfSignedIn({ children }: { children: React.ReactNode }) {
  const { user, loading } = useAuth()

  if (loading) return <BootScreen />
  if (user) return <Navigate to="/app" replace />

  return children
}

export default function App() {
  return (
    <Routes>
      <Route
        path="/"
        element={
          <RedirectIfSignedIn>
            <Landing />
          </RedirectIfSignedIn>
        }
      />
      <Route
        path="/signin"
        element={
          <RedirectIfSignedIn>
            <SignIn />
          </RedirectIfSignedIn>
        }
      />
      <Route
        path="/signup"
        element={
          <RedirectIfSignedIn>
            <SignUp />
          </RedirectIfSignedIn>
        }
      />

      <Route
        element={
          <Suspense fallback={<BootScreen />}>
            <RequireAuth />
          </Suspense>
        }
      >
        <Route path="/onboarding" element={<Onboarding />} />

        <Route element={<RequireApiKey />}>
          <Route path="/app" element={<AppShell />}>
            <Route index element={<Dashboard />} />
            <Route path="roadmaps" element={<Roadmaps />} />
            <Route path="roadmaps/:roadmapId" element={<RoadmapDetail />} />
            <Route path="topics/:topicId" element={<TopicChat />} />
            <Route path="settings" element={<Settings />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
