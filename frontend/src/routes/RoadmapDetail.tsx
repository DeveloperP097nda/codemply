import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { motion } from 'motion/react'
import { ArrowLeft, ArrowRight, Check, CircleDashed, Play, RotateCcw, Trash2 } from 'lucide-react'
import { api, ApiError, type RoadmapTopic } from '@/lib/api'
import { cn, relativeTime } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { useToast } from '@/components/ui/Toast'
import { Badge, Card, ProgressBar, Skeleton } from '@/components/ui/primitives'
import { DeleteRoadmapDialog, type DeletableRoadmap } from '@/components/DeleteRoadmapDialog'
import { ProjectCard } from '@/components/ProjectCard'
import { ChallengeCard } from '@/components/ChallengeCard'

export function RoadmapDetail() {
  const { roadmapId = '' } = useParams()

  const [deleting, setDeleting] = useState<DeletableRoadmap | null>(null)

  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const toast = useToast()

  const { data: roadmap, isPending, isError } = useQuery({
    queryKey: ['roadmap', roadmapId],
    queryFn: () => api.getRoadmap(roadmapId),
  })

  const reopen = useMutation({
    mutationFn: (topicId: string) => api.reopenTopic(topicId),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['roadmap', roadmapId] }),
        queryClient.invalidateQueries({ queryKey: ['roadmaps'] }),
      ])
      toast({ tone: 'info', title: 'Topic reopened' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not reopen this topic',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  if (isPending) return <RoadmapSkeleton />

  if (isError || !roadmap) {
    return (
      <div className="mx-auto max-w-3xl px-5 py-16 text-center sm:px-8">
        <h1 className="text-lg font-medium">Roadmap not found</h1>
        <p className="mt-1.5 text-sm text-text-muted">
          It may have been removed, or it belongs to another account.
        </p>
        <Link to="/app" className="mt-6 inline-block">
          <Button variant="secondary">Back to roadmaps</Button>
        </Link>
      </div>
    )
  }

  const topics = roadmap.topics.filter((topic) => !topic.isChallengeTopic)
  const challengeTopic = roadmap.topics.find((topic) => topic.isChallengeTopic)

  const completed = topics.filter((topic) => topic.status === 'Completed').length
  const allDone = topics.length > 0 && completed === topics.length

  const nextTopic = topics.find((topic) => topic.status !== 'Completed')

  return (
    <div className="h-full overflow-y-auto">
    <div className="mx-auto max-w-7xl px-5 py-8 sm:px-8 sm:py-10">
      <Link
        to="/app/roadmaps"
        className="inline-flex items-center gap-1.5 text-[13px] text-text-muted transition-colors hover:text-text"
      >
        <ArrowLeft className="size-3.5" />
        Roadmaps
      </Link>

      <header className="mt-5">
        <div className="flex flex-wrap items-start justify-between gap-4">
          <div className="min-w-0">
            <h1 className="text-2xl font-semibold tracking-tight sm:text-3xl">{roadmap.topic}</h1>
            <p className="mt-1.5 text-[13px] text-text-subtle">
              {topics.length} topics · created {relativeTime(roadmap.generatedAt)}
              {roadmap.sourceType === 'Resume' && ' · from your resume'}
            </p>
          </div>

          <div className="flex items-center gap-2">
            {nextTopic && (
              <Link to={`/app/topics/${nextTopic.id}`}>
                <Button>
                  <Play className="size-3.5" />
                  {completed === 0 ? 'Start learning' : 'Continue'}
                </Button>
              </Link>
            )}

            <Button
              variant="ghost"
              aria-label="Delete roadmap"
              onClick={() => setDeleting({ id: roadmap.id, topic: roadmap.topic })}
              className="text-text-subtle hover:bg-danger-soft hover:text-danger"
            >
              <Trash2 className="size-4" />
            </Button>
          </div>
        </div>

        <div className="mt-6 space-y-2">
          <div className="flex items-baseline justify-between text-[13px]">
            <span className="text-text-muted">
              {completed} of {topics.length} complete
            </span>
            <span className="font-mono text-[12px] text-text-subtle">
              {Math.round((completed / Math.max(topics.length, 1)) * 100)}%
            </span>
          </div>
          <ProgressBar value={completed} total={topics.length} />
        </div>
      </header>

      <div className="mt-8 grid gap-6 lg:grid-cols-[minmax(0,1fr)_380px] lg:items-start">
        <div className="min-w-0 space-y-3">
          {challengeTopic && (
            <Link
              to={`/app/topics/${challengeTopic.id}`}
              className="group flex items-center justify-between gap-3 rounded-card border border-accent/40 bg-accent-soft/20 px-4 py-3.5 transition-colors hover:border-accent sm:px-5"
            >
              <div className="min-w-0">
                <p className="text-[15px] font-medium">Your challenges</p>
                <p className="text-[13px] text-text-muted">
                  Work of the kind teams actually ask for.
                </p>
              </div>
              <ArrowRight className="size-4 shrink-0 text-accent transition-transform duration-150 group-hover:translate-x-0.5" />
            </Link>
          )}

          <ol className="space-y-2.5">
            {topics.map((topic, index) => (
              <TopicRow
                key={topic.id}
                topic={topic}
                index={index}
                isNext={topic.id === nextTopic?.id}
                onReopen={() => reopen.mutate(topic.id)}
                reopening={reopen.isPending && reopen.variables === topic.id}
              />
            ))}
          </ol>
        </div>

        <aside className="space-y-4 lg:sticky lg:top-8">
          <ProjectCard roadmapId={roadmapId} />
          <ChallengeCard roadmapId={roadmapId} allDone={allDone} />
        </aside>
      </div>

      <DeleteRoadmapDialog
        roadmap={deleting}
        onClose={() => setDeleting(null)}
        onDeleted={() => navigate('/app/roadmaps', { replace: true })}
      />
    </div>
    </div>
  )
}

function TopicRow({
  topic,
  index,
  isNext,
  onReopen,
  reopening,
}: {
  topic: RoadmapTopic
  index: number
  isNext: boolean
  onReopen: () => void
  reopening: boolean
}) {
  const complete = topic.status === 'Completed'

  return (
    <motion.li
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.3, delay: Math.min(index, 10) * 0.03, ease: [0.22, 1, 0.36, 1] }}
    >
      <div className="group relative">
        <Card
          className={cn(
            'flex gap-4 p-4 transition-all duration-200 group-hover:border-border-strong sm:p-5',
            isNext && 'border-accent/45 bg-accent-soft/15',
          )}
        >
          <Link
            to={`/app/topics/${topic.id}`}
            aria-label={topic.title}
            className="absolute inset-0 z-10 rounded-card"
          />
          <div
            className={cn(
              'mt-0.5 grid size-7 shrink-0 place-items-center rounded-full border text-[12px] font-medium',
              complete
                ? 'border-transparent bg-accent text-accent-fg'
                : topic.status === 'InProgress'
                  ? 'border-accent text-accent'
                  : 'border-border text-text-subtle',
            )}
          >
            {complete ? (
              <Check className="size-3.5" strokeWidth={3} />
            ) : topic.status === 'InProgress' ? (
              <CircleDashed className="size-3.5" />
            ) : (
              index + 1
            )}
          </div>

          <div className="min-w-0 flex-1">
            <div className="flex flex-wrap items-center gap-2">
              <h2
                className={cn(
                  'text-[15px] font-medium',
                  complete && 'text-text-muted line-through decoration-text-subtle/40',
                )}
              >
                {topic.title}
              </h2>
              {isNext && <Badge tone="accent">Up next</Badge>}
              {topic.status === 'InProgress' && !isNext && <Badge tone="accent">In progress</Badge>}
            </div>

            {topic.summary && (
              <p className="mt-1 text-[13px] leading-relaxed text-text-muted text-pretty">
                {topic.summary}
              </p>
            )}

            {complete && topic.completedAt && (
              <p className="mt-1.5 text-[12px] text-text-subtle">
                Completed {relativeTime(topic.completedAt)}
              </p>
            )}
          </div>

          {complete ? (
            <Button
              variant="ghost"
              size="sm"
              loading={reopening}
              onClick={onReopen}
              className="relative z-20 shrink-0 self-start"
            >
              <RotateCcw className="size-3.5" />
              <span className="hidden sm:inline">Reopen</span>
            </Button>
          ) : (
            <ArrowRight className="mt-1 size-4 shrink-0 self-start text-text-subtle opacity-0 transition-all duration-200 group-hover:translate-x-0.5 group-hover:opacity-100" />
          )}
        </Card>
      </div>
    </motion.li>
  )
}

function RoadmapSkeleton() {
  return (
    <div className="mx-auto max-w-3xl px-5 py-8 sm:px-8 sm:py-12">
      <Skeleton className="h-4 w-24" />
      <Skeleton className="mt-6 h-9 w-56" />
      <Skeleton className="mt-3 h-4 w-40" />
      <Skeleton className="mt-8 h-1.5 w-full" />
      <div className="mt-9 space-y-2.5">
        {[0, 1, 2, 3, 4].map((index) => (
          <Card key={index} className="flex gap-4 p-5">
            <Skeleton className="size-7 shrink-0 rounded-full" />
            <div className="flex-1 space-y-2">
              <Skeleton className="h-4 w-44" />
              <Skeleton className="h-3 w-full max-w-md" />
            </div>
          </Card>
        ))}
      </div>
    </div>
  )
}
