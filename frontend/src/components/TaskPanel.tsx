import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import { useState } from 'react'
import {
  BrainCircuit,
  Check,
  ClipboardList,
  Loader2,
  Send,
  Sparkles,
  Swords,
  Wrench,
} from 'lucide-react'
import { Markdown } from '@/components/Markdown'
import { QuizDialog } from '@/components/QuizDialog'
import { api, ApiError, type LearningTask } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Badge, ProgressBar, Skeleton } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

const verificationLabels: Record<LearningTask['verificationType'], string> = {
  CodeCheck: 'Write code',
  Quiz: 'Explain it',
  Both: 'Code + explain',
}

export function TaskPanel({
  topicId,
  readOnly,
  onAskTutor,
  onReviewed,
}: {
  topicId: string
  readOnly: boolean
  onAskTutor: (text: string) => void
  onReviewed?: () => void
}) {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [quizTask, setQuizTask] = useState<LearningTask | null>(null)

  const { data: devices } = useQuery({
    queryKey: ['companion-devices'],
    queryFn: api.listDevices,
    staleTime: 30_000,
  })

  const companionOnline = devices?.some((device) => device.online) ?? false

  const review = useMutation({
    mutationFn: (taskId: string) => api.reviewTask(taskId),
    onSuccess: async (result) => {
      await queryClient.invalidateQueries({ queryKey: ['tasks', topicId] })
      await queryClient.invalidateQueries({ queryKey: ['transcript', topicId] })
      await queryClient.invalidateQueries({ queryKey: ['roadmap'] })

      toast({
        tone: result.verdict === 'Pass' ? 'success' : 'info',
        title: result.verdict === 'Pass' ? 'Looks right' : 'Needs another pass',
        description: result.verificationQuestion
          ? 'Your tutor asked a follow-up question.'
          : undefined,
      })

      onReviewed?.()
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not review your code',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const { data: tasks, isPending } = useQuery({
    queryKey: ['tasks', topicId],
    queryFn: () => api.getTasks(topicId),
  })

  const write = (next: LearningTask[]) => queryClient.setQueryData(['tasks', topicId], next)

  const generate = useMutation({
    mutationFn: () => api.generateTasks(topicId),
    onSuccess: write,
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not build the task list',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const toggle = useMutation({
    mutationFn: ({ task }: { task: LearningTask }) =>
      api.setTaskStatus(task.id, task.status === 'Completed' ? 'NotStarted' : 'Completed'),
    onSuccess: async (next) => {
      write(next)
      await queryClient.invalidateQueries({ queryKey: ['roadmap'] })
      await queryClient.invalidateQueries({ queryKey: ['roadmaps'] })
      await queryClient.invalidateQueries({ queryKey: ['topic', topicId] })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not update that task',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  if (isPending) {
    return (
      <div className="space-y-3 p-4">
        <p className="flex items-center gap-2 text-[12px] text-text-muted">
          <Loader2 className="size-3.5 animate-spin" />
          Your tutor is setting your work
        </p>
        <Skeleton className="h-14 w-full" />
        <Skeleton className="h-14 w-full" />
      </div>
    )
  }

  const done = tasks?.filter((task) => task.status === 'Completed').length ?? 0

  if (!tasks?.length) {
    return (
      <div className="p-4">
        <div className="rounded-xl border border-border bg-bg p-4 text-center">
          <div className="mx-auto grid size-9 place-items-center rounded-xl border border-border bg-surface">
            <ClipboardList className="size-4 text-text-subtle" />
          </div>
          <p className="mt-3 text-[13px] font-medium">No tasks yet</p>
          <p className="mt-1 text-[12px] leading-relaxed text-text-muted text-pretty">
            Your tutor could not set work for this topic. Add an API key in Settings if you have
            not yet.
          </p>
          <Button
            size="sm"
            className="mt-3 w-full"
            loading={generate.isPending}
            onClick={() => generate.mutate()}
          >
            <Sparkles className="size-3.5" />
            Try again
          </Button>
        </div>
      </div>
    )
  }

  return (
    <div className="p-4">
      <div className="flex items-baseline justify-between gap-3">
        <h2 className="text-[13px] font-medium">Tasks</h2>
        <span className="font-mono text-[11px] text-text-subtle">
          {done}/{tasks.length}
        </span>
      </div>

      <ProgressBar value={done} total={tasks.length} className="mt-2" />

      <ol className="mt-4 space-y-2">
        <AnimatePresence initial={false}>
          {tasks.map((task, index) => {
            const complete = task.status === 'Completed'

            return (
              <motion.li
                key={task.id}
                initial={{ opacity: 0, y: 6 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ duration: 0.25, delay: Math.min(index, 6) * 0.03 }}
                className={cn(
                  'rounded-xl border border-border bg-surface p-3 transition-colors',
                  complete && 'bg-bg',
                )}
              >
                <div className="flex gap-2.5">
                  <button
                    type="button"
                    role="checkbox"
                    aria-checked={complete}
                    aria-label={complete ? 'Mark as not done' : 'Mark as done'}
                    disabled={readOnly || toggle.isPending}
                    onClick={() => toggle.mutate({ task })}
                    className={cn(
                      'mt-0.5 grid size-4.5 shrink-0 place-items-center rounded-md border transition-colors',
                      complete
                        ? 'border-transparent bg-accent text-accent-fg'
                        : 'border-border-strong hover:border-accent',
                      (readOnly || toggle.isPending) && 'cursor-not-allowed opacity-60',
                    )}
                  >
                    {complete && <Check className="size-3" strokeWidth={3.5} />}
                  </button>

                  <div className="min-w-0 flex-1">
                    {task.isChallenge ? (
                      <div
                        className={cn(
                          'text-[13px] leading-relaxed',
                          complete && 'text-text-muted',
                        )}
                      >
                        <Markdown>{task.description}</Markdown>
                      </div>
                    ) : (
                      <p
                        className={cn(
                          'text-[13px] leading-relaxed text-pretty',
                          complete && 'text-text-muted line-through decoration-text-subtle/40',
                        )}
                      >
                        {task.description}
                      </p>
                    )}

                    {task.tutorFeedback && !complete && (
                      <p className="mt-1.5 border-l-2 border-warning/40 pl-2.5 text-[12px] leading-relaxed text-text-muted text-pretty">
                        {task.tutorFeedback}
                      </p>
                    )}

                    <div className="mt-2 flex flex-wrap items-center gap-2">
                      {task.isChallenge && task.level ? (
                        <Badge tone="accent">
                          <Swords className="size-2.5" />
                          {task.level}
                        </Badge>
                      ) : (
                        <Badge>
                          <Wrench className="size-2.5" />
                          {verificationLabels[task.verificationType]}
                        </Badge>
                      )}

                      {task.status === 'AwaitingReview' && (
                        <Badge tone="warning">Answer the follow-up</Badge>
                      )}

                      {!complete && !readOnly && (
                        <button
                          type="button"
                          onClick={() => onAskTutor(`Help me with this task: ${task.description}`)}
                          className="text-[11px] text-text-muted underline-offset-4 transition-colors hover:text-accent hover:underline"
                        >
                          Ask the tutor
                        </button>
                      )}

                      {!complete && !readOnly && task.verificationType !== 'CodeCheck' && (
                        <button
                          type="button"
                          onClick={() => setQuizTask(task)}
                          className="inline-flex items-center gap-1 text-[11px] text-accent underline-offset-4 transition-colors hover:underline"
                        >
                          <BrainCircuit className="size-3" />
                          Quiz me
                        </button>
                      )}

                      {!complete && !readOnly && task.verificationType !== 'Quiz' && (
                        <button
                          type="button"
                          disabled={!companionOnline || review.isPending}
                          onClick={() => review.mutate(task.id)}
                          title={
                            companionOnline
                              ? 'Send this task’s changes for review'
                              : 'Start your companion agent to use this'
                          }
                          className={cn(
                            'inline-flex items-center gap-1 text-[11px] underline-offset-4 transition-colors',
                            companionOnline
                              ? 'text-accent hover:underline'
                              : 'cursor-not-allowed text-text-subtle',
                          )}
                        >
                          {review.isPending && review.variables === task.id ? (
                            <Loader2 className="size-3 animate-spin" />
                          ) : (
                            <Send className="size-3" />
                          )}
                          I&rsquo;m done
                        </button>
                      )}
                    </div>
                  </div>
                </div>
              </motion.li>
            )
          })}
        </AnimatePresence>
      </ol>

      <QuizDialog task={quizTask} topicId={topicId} onClose={() => setQuizTask(null)} />
    </div>
  )
}
