import { Link } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { CheckCircle2, Code2, Flame, Target } from 'lucide-react'
import { api, type ActivityDay, type ProgressSummary } from '@/lib/api'
import { cn, relativeTime } from '@/lib/utils'
import { Badge, Card, Skeleton } from '@/components/ui/primitives'

export function ProgressOverview() {
  const { data, isPending } = useQuery({
    queryKey: ['progress'],
    queryFn: api.getProgress,
  })

  if (isPending) {
    return (
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        {[0, 1, 2, 3].map((index) => (
          <Card key={index} className="p-4">
            <Skeleton className="h-3 w-20" />
            <Skeleton className="mt-3 h-7 w-14" />
          </Card>
        ))}
      </div>
    )
  }

  if (!data || data.topicCount === 0) return null

  const accuracy =
    data.questionsAnswered === 0
      ? null
      : Math.round((data.questionsCorrect / data.questionsAnswered) * 100)

  return (
    <div className="space-y-4">
      <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <Stat
          icon={<Target className="size-3.5" />}
          label="Topics done"
          value={`${data.topicsCompleted}/${data.topicCount}`}
        />
        <Stat
          icon={<CheckCircle2 className="size-3.5" />}
          label="Tasks done"
          value={`${data.tasksCompleted}/${data.taskCount}`}
        />
        <Stat
          icon={<Flame className="size-3.5" />}
          label="Day streak"
          value={String(data.currentStreak)}
          hint={data.longestStreak > data.currentStreak ? `best ${data.longestStreak}` : undefined}
        />
        <Stat
          icon={<Code2 className="size-3.5" />}
          label={accuracy === null ? 'Code reviews' : 'Quiz accuracy'}
          value={accuracy === null ? String(data.codeReviews) : `${accuracy}%`}
          hint={
            accuracy === null
              ? undefined
              : `${data.questionsCorrect}/${data.questionsAnswered} right`
          }
        />
      </div>

      <div className="grid gap-4 lg:grid-cols-[1fr_320px]">
        <ActivityGrid activity={data.activity} />
        <RecentList recent={data.recent} />
      </div>
    </div>
  )
}

function Stat({
  icon,
  label,
  value,
  hint,
}: {
  icon: React.ReactNode
  label: string
  value: string
  hint?: string
}) {
  return (
    <Card className="p-4">
      <p className="flex items-center gap-1.5 text-[12px] text-text-muted">
        <span className="text-text-subtle">{icon}</span>
        {label}
      </p>
      <p className="mt-2 flex items-baseline gap-2">
        <span className="text-2xl font-semibold tracking-tight tabular-nums">{value}</span>
        {hint && <span className="text-[12px] text-text-subtle">{hint}</span>}
      </p>
    </Card>
  )
}

function ActivityGrid({ activity }: { activity: ActivityDay[] }) {
  const busiest = Math.max(...activity.map((day) => day.events), 1)

  const level = (events: number) => {
    if (events === 0) return 0
    const share = events / busiest

    return share > 0.66 ? 3 : share > 0.33 ? 2 : 1
  }

  const shades = [
    'bg-elevated',
    'bg-accent/30',
    'bg-accent/60',
    'bg-accent',
  ]

  const weeks: ActivityDay[][] = []

  for (let index = 0; index < activity.length; index += 7) {
    weeks.push(activity.slice(index, index + 7))
  }

  return (
    <Card className="p-4 sm:p-5">
      <h2 className="text-[13px] font-medium">Last 12 weeks</h2>

      <div className="mt-4 overflow-x-auto">
        <div className="flex gap-1">
          {weeks.map((week, index) => (
            <div key={index} className="flex flex-col gap-1">
              {week.map((day) => (
                <span
                  key={day.date}
                  title={`${day.date} · ${day.events} ${day.events === 1 ? 'event' : 'events'}`}
                  className={cn('size-2.5 rounded-[3px]', shades[level(day.events)])}
                />
              ))}
            </div>
          ))}
        </div>
      </div>

      <div className="mt-3 flex items-center justify-end gap-1.5 text-[11px] text-text-subtle">
        Less
        {shades.map((shade) => (
          <span key={shade} className={cn('size-2.5 rounded-[3px]', shade)} />
        ))}
        More
      </div>
    </Card>
  )
}

function RecentList({ recent }: { recent: ProgressSummary['recent'] }) {
  if (recent.length === 0) return null

  return (
    <Card className="p-4 sm:p-5">
      <h2 className="text-[13px] font-medium">Pick up where you left off</h2>

      <ul className="mt-3 space-y-1">
        {recent.map((topic) => (
          <li key={topic.topicId}>
            <Link
              to={`/app/topics/${topic.topicId}`}
              className="group flex items-start justify-between gap-3 rounded-lg px-2 py-2 transition-colors hover:bg-elevated"
            >
              <div className="min-w-0">
                <p className="truncate text-[13px] font-medium">{topic.title}</p>
                <p className="truncate text-[12px] text-text-subtle">
                  {topic.roadmapTopic} · {relativeTime(topic.at)}
                </p>
              </div>
              {topic.status === 'Completed' ? (
                <Badge tone="success">Done</Badge>
              ) : (
                <Badge tone="accent">Open</Badge>
              )}
            </Link>
          </li>
        ))}
      </ul>
    </Card>
  )
}
