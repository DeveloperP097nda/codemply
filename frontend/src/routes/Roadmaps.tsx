import { useState } from 'react'
import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { motion } from 'motion/react'
import { CheckCircle2, Compass, Plus, Trash2 } from 'lucide-react'
import { api, type RoadmapSummary } from '@/lib/api'
import { relativeTime } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Badge, Card, EmptyState, ProgressBar, Skeleton } from '@/components/ui/primitives'
import { DeleteRoadmapDialog, type DeletableRoadmap } from '@/components/DeleteRoadmapDialog'
import { CreateRoadmapModal } from './CreateRoadmapModal'

export function Roadmaps() {
  const [creating, setCreating] = useState(false)
  const [deleting, setDeleting] = useState<DeletableRoadmap | null>(null)

  const { data: roadmaps, isPending } = useQuery({
    queryKey: ['roadmaps'],
    queryFn: api.listRoadmaps,
  })

  return (
    <div className="h-full overflow-y-auto">
      <div className="mx-auto max-w-7xl px-5 py-8 sm:px-8 sm:py-10">
        <header className="flex flex-wrap items-end justify-between gap-4">
          <div>
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">Roadmaps</h1>
            <p className="mt-1.5 text-sm text-text-muted">
              Each one is a project you build while the tutor teaches.
            </p>
          </div>

          <Button onClick={() => setCreating(true)}>
            <Plus className="size-4" />
            New roadmap
          </Button>
        </header>

        <section className="mt-8">
          {isPending ? (
            <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              {[0, 1, 2, 3, 4, 5].map((index) => (
                <Card key={index} className="p-5">
                  <Skeleton className="h-5 w-32" />
                  <Skeleton className="mt-3 h-3 w-24" />
                  <Skeleton className="mt-6 h-1.5 w-full" />
                </Card>
              ))}
            </div>
          ) : roadmaps && roadmaps.length > 0 ? (
            <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              {roadmaps.map((roadmap, index) => (
                <RoadmapCard
                  key={roadmap.id}
                  roadmap={roadmap}
                  index={index}
                  onDelete={() => setDeleting({ id: roadmap.id, topic: roadmap.topic })}
                />
              ))}
            </div>
          ) : (
            <Card>
              <EmptyState
                icon={<Compass className="size-5" />}
                title="No roadmaps yet"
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
        </section>

        <CreateRoadmapModal open={creating} onClose={() => setCreating(false)} />

        <DeleteRoadmapDialog roadmap={deleting} onClose={() => setDeleting(null)} />
      </div>
    </div>
  )
}

function RoadmapCard({
  roadmap,
  index,
  onDelete,
}: {
  roadmap: RoadmapSummary
  index: number
  onDelete: () => void
}) {
  const done = roadmap.completedTopicCount === roadmap.topicCount && roadmap.topicCount > 0

  return (
    <motion.div
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, delay: Math.min(index, 6) * 0.04, ease: [0.22, 1, 0.36, 1] }}
      className="group relative h-full"
    >
      <Card className="h-full p-5 transition-all duration-200 group-hover:border-border-strong group-hover:shadow-lg group-hover:shadow-black/[0.03] dark:group-hover:shadow-black/20">
        <Link
          to={`/app/roadmaps/${roadmap.id}`}
          aria-label={roadmap.topic}
          className="absolute inset-0 z-10 rounded-card"
        />

        <div className="flex items-start justify-between gap-3">
          <h2 className="text-base font-medium tracking-tight">{roadmap.topic}</h2>

          <div className="flex shrink-0 items-center gap-1.5">
            {done ? (
              <Badge tone="success">
                <CheckCircle2 className="size-3" />
                Complete
              </Badge>
            ) : (
              <Badge tone={roadmap.completedTopicCount > 0 ? 'accent' : 'neutral'}>
                {roadmap.completedTopicCount > 0 ? 'In progress' : 'Not started'}
              </Badge>
            )}

            <button
              type="button"
              onClick={onDelete}
              aria-label={`Delete ${roadmap.topic}`}
              className="relative z-20 rounded-lg p-1.5 text-text-subtle opacity-0 transition-all duration-150 hover:bg-danger-soft hover:text-danger focus-visible:opacity-100 group-hover:opacity-100"
            >
              <Trash2 className="size-3.5" />
            </button>
          </div>
        </div>

        <p className="mt-1 text-[13px] text-text-subtle">
          Created {relativeTime(roadmap.generatedAt)}
        </p>

        <div className="mt-6 space-y-2">
          <div className="flex items-baseline justify-between text-[13px]">
            <span className="text-text-muted">
              {roadmap.completedTopicCount} of {roadmap.topicCount} topics
            </span>
            <span className="font-mono text-[12px] text-text-subtle">
              {roadmap.topicCount === 0
                ? '0%'
                : `${Math.round((roadmap.completedTopicCount / roadmap.topicCount) * 100)}%`}
            </span>
          </div>
          <ProgressBar value={roadmap.completedTopicCount} total={roadmap.topicCount} />
        </div>
      </Card>
    </motion.div>
  )
}
