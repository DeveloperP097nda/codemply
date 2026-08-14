import { useState } from 'react'
import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { ArrowRight, Compass, Plus } from 'lucide-react'
import { api } from '@/lib/api'
import { useAuth } from '@/lib/auth'
import { Button } from '@/components/ui/Button'
import { Card, EmptyState, ProgressBar, Skeleton } from '@/components/ui/primitives'
import { ProgressOverview } from '@/components/ProgressOverview'
import { CreateRoadmapModal } from './CreateRoadmapModal'

export function Dashboard() {
  const [creating, setCreating] = useState(false)
  const { user } = useAuth()

  const { data: roadmaps, isPending } = useQuery({
    queryKey: ['roadmaps'],
    queryFn: api.listRoadmaps,
  })

  const greeting = user?.email.split('@')[0] ?? 'there'
  const active = roadmaps?.filter((roadmap) => roadmap.completedTopicCount < roadmap.topicCount)

  return (
    <div className="h-full overflow-y-auto">
      <div className="mx-auto max-w-7xl px-5 py-8 sm:px-8 sm:py-10">
        <header className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">
              Hello, <span className="text-text-muted">{greeting}</span>
            </h1>
            <p className="mt-1.5 text-sm text-text-muted">
              {roadmaps?.length
                ? 'Here is where you are.'
                : 'Start by telling us what you want to build.'}
            </p>
          </div>

          <Button onClick={() => setCreating(true)}>
            <Plus className="size-4" />
            New roadmap
          </Button>
        </header>

        {isPending ? (
          <div className="mt-8 grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
            {[0, 1, 2, 3].map((index) => (
              <Card key={index} className="p-4">
                <Skeleton className="h-3 w-20" />
                <Skeleton className="mt-3 h-7 w-14" />
              </Card>
            ))}
          </div>
        ) : roadmaps?.length ? (
          <>
            <section className="mt-8">
              <ProgressOverview />
            </section>

            {active && active.length > 0 && (
              <section className="mt-8">
                <div className="flex items-baseline justify-between gap-4">
                  <h2 className="text-[15px] font-medium">Keep going</h2>
                  <Link
                    to="/app/roadmaps"
                    className="inline-flex items-center gap-1 text-[13px] text-text-muted underline-offset-4 transition-colors hover:text-accent hover:underline"
                  >
                    All roadmaps
                    <ArrowRight className="size-3.5" />
                  </Link>
                </div>

                <div className="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
                  {active.slice(0, 6).map((roadmap) => (
                    <Link key={roadmap.id} to={`/app/roadmaps/${roadmap.id}`} className="group">
                      <Card className="h-full p-4 transition-all duration-200 group-hover:border-border-strong">
                        <div className="flex items-start justify-between gap-3">
                          <h3 className="text-[15px] font-medium tracking-tight">
                            {roadmap.topic}
                          </h3>
                          <ArrowRight className="mt-0.5 size-4 shrink-0 text-text-subtle opacity-0 transition-all duration-150 group-hover:translate-x-0.5 group-hover:opacity-100" />
                        </div>

                        <div className="mt-4 space-y-1.5">
                          <p className="text-[12px] text-text-muted">
                            {roadmap.completedTopicCount} of {roadmap.topicCount} topics
                          </p>
                          <ProgressBar
                            value={roadmap.completedTopicCount}
                            total={roadmap.topicCount}
                          />
                        </div>
                      </Card>
                    </Link>
                  ))}
                </div>
              </section>
            )}
          </>
        ) : (
          <Card className="mt-8">
            <EmptyState
              icon={<Compass className="size-5" />}
              title="Nothing here yet"
              description="Tell us a skill you want, or paste your resume and we'll find the gaps worth closing."
              action={
                <Button onClick={() => setCreating(true)}>
                  <Plus className="size-4" />
                  Create your first roadmap
                </Button>
              }
            />
          </Card>
        )}

        <CreateRoadmapModal open={creating} onClose={() => setCreating(false)} />
      </div>
    </div>
  )
}
