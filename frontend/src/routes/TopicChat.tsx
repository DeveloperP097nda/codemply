import { useEffect, useLayoutEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import {
  ArrowLeft,
  ArrowUp,
  CheckCircle2,
  ClipboardList,
  GraduationCap,
  Square,
} from 'lucide-react'
import { api, ApiError, type TutorTurn } from '@/lib/api'
import { streamReply } from '@/lib/tutorStream'
import { cn, initialsFrom } from '@/lib/utils'
import { useAuth } from '@/lib/auth'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { Badge, ProgressBar, Skeleton, TypingDots } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'
import { Markdown } from '@/components/Markdown'
import { TaskPanel } from '@/components/TaskPanel'
import { TopicComplete } from '@/components/TopicComplete'
import { useVoice, VoiceControls, VoiceStatus } from '@/components/VoiceControls'

const openers = [
  'I’m ready — where do we start?',
  'Explain this topic to me.',
  'Walk me through the first task.',
]

export function TopicChat() {
  const { topicId = '' } = useParams()

  const [draft, setDraft] = useState('')
  const [pending, setPending] = useState<string>()
  const [streamed, setStreamed] = useState('')
  const [streaming, setStreaming] = useState(false)
  const [showTasks, setShowTasks] = useState(false)

  const bottomRef = useRef<HTMLDivElement>(null)
  const composerRef = useRef<HTMLTextAreaElement>(null)
  const cancelRef = useRef<(() => void) | undefined>(undefined)
  const submitRef = useRef<(text: string) => void>(() => {})

  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const toast = useToast()
  const { user } = useAuth()

  useEffect(() => () => cancelRef.current?.(), [])

  const voice = useVoice({
    autoSend: false,
    onTranscript: (text, send) => {
      if (send) submitRef.current(text)
      else setDraft((current) => (current ? `${current} ${text}` : text))
    },
    onProblem: (message) => toast({ tone: 'error', title: 'Microphone', description: message }),
  })

  const { data, isPending, isError } = useQuery({
    queryKey: ['transcript', topicId],
    queryFn: () => api.getTranscript(topicId),
  })

  const { data: topic } = useQuery({
    queryKey: ['topic', topicId],
    queryFn: () => api.getTopic(topicId),
  })

  const { data: tasks } = useQuery({
    queryKey: ['tasks', topicId],
    queryFn: () => api.getTasks(topicId),
  })

  const reopen = useMutation({
    mutationFn: () => api.reopenTopic(topicId),
    onSuccess: async () => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['transcript', topicId] }),
        queryClient.invalidateQueries({ queryKey: ['topic', topicId] }),
        queryClient.invalidateQueries({ queryKey: ['roadmaps'] }),
        queryClient.invalidateQueries({ queryKey: ['roadmap'] }),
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

  const messages = data?.messages ?? []
  const isDone = data?.topicStatus === 'Completed'

  const doneTasks = tasks?.filter((task) => task.status === 'Completed').length ?? 0

  useLayoutEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: messages.length > 2 ? 'smooth' : 'auto' })
  }, [messages.length, pending, streamed])

  useEffect(() => {
    if (!isPending && !isDone) composerRef.current?.focus()
  }, [isPending, isDone])

  const submit = (text: string) => {
    const trimmed = text.trim()
    if (!trimmed || streaming) return

    setDraft('')
    setPending(trimmed)
    setStreamed('')
    setStreaming(true)

    let spoken = ''

    cancelRef.current = streamReply(topicId, trimmed, {
      onChunk: (chunk) =>
        setStreamed((current) => {
          spoken = current + chunk

          return spoken
        }),
      onDone: async () => {
        setStreaming(false)
        setPending(undefined)
        setStreamed('')

        await queryClient.invalidateQueries({ queryKey: ['transcript', topicId] })
        await queryClient.invalidateQueries({ queryKey: ['topic', topicId] })

        if (spoken) void voice.speakReply(spoken)
      },
      onError: (message) => {
        setStreaming(false)
        setPending(undefined)
        setStreamed('')
        setDraft(trimmed)

        toast({ tone: 'error', title: 'Message not sent', description: message })
      },
    })
  }

  submitRef.current = submit

  const stop = () => {
    cancelRef.current?.()
    setStreaming(false)
    setPending(undefined)
    setStreamed('')
  }

  if (isError) {
    return (
      <div className="absolute inset-0 grid place-items-center px-5 text-center">
        <div>
          <h1 className="text-lg font-medium">Topic not found</h1>
          <p className="mt-1.5 text-sm text-text-muted">
            It may belong to another account, or the roadmap was removed.
          </p>
          <Link to="/app/roadmaps" className="mt-6 inline-block">
            <Button variant="secondary">Back to roadmaps</Button>
          </Link>
        </div>
      </div>
    )
  }

  return (
    <div className="absolute inset-0 grid grid-cols-1 lg:grid-cols-[minmax(0,1fr)_360px] xl:grid-cols-[minmax(0,1fr)_400px]">
      <section className="grid min-h-0 min-w-0 grid-rows-[auto_auto_minmax(0,1fr)_auto]">
        <header className="flex items-center gap-3 border-b border-border bg-surface/85 px-4 py-2.5 backdrop-blur-xl sm:px-6">
          <button
            onClick={() =>
              topic ? navigate(`/app/roadmaps/${topic.roadmapId}`) : navigate(-1)
            }
            aria-label="Back to roadmap"
            className="-ml-1.5 rounded-lg p-1.5 text-text-muted transition-colors hover:bg-elevated hover:text-text"
          >
            <ArrowLeft className="size-4" />
          </button>

          <div className="min-w-0 flex-1">
            <h1 className="truncate text-[14px] font-medium leading-tight">
              {topic?.title ?? 'Tutor session'}
            </h1>
            <p className="truncate text-[12px] text-text-subtle">
              {topic
                ? `${topic.roadmapTopic} · ${topic.position} of ${topic.topicCount}`
                : 'Loading…'}
            </p>
          </div>

          {isDone ? (
            <Badge tone="success">
              <CheckCircle2 className="size-3" />
              Complete
            </Badge>
          ) : (
            <VoiceControls voice={voice} />
          )}

          <button
            onClick={() => setShowTasks(true)}
            className="flex items-center gap-1.5 rounded-lg border border-border px-2.5 py-1.5 text-[12px] text-text-muted transition-colors hover:border-border-strong hover:text-text lg:hidden"
          >
            <ClipboardList className="size-3.5" />
            {tasks?.length ? `${doneTasks}/${tasks.length}` : 'Tasks'}
          </button>
        </header>

        <div className="min-h-0">
          {tasks && tasks.length > 0 && !isDone && (
            <ProgressBar
              value={doneTasks}
              total={tasks.length}
              className="h-0.5 rounded-none"
            />
          )}
          <VoiceStatus voice={voice} />
        </div>

        <div className="min-h-0 overflow-y-auto overscroll-contain">
          <div className="mx-auto w-full max-w-3xl px-4 py-6 sm:px-6">
            {isPending ? (
              <ChatSkeleton />
            ) : isDone && topic ? (
              <TopicComplete
                topic={topic}
                reopening={reopen.isPending}
                onReopen={() => reopen.mutate()}
              />
            ) : messages.length === 0 && !pending ? (
              <Welcome onPick={submit} disabled={streaming} />
            ) : (
              <div className="space-y-6">
                {messages.map((turn, index) => (
                  <Message key={index} turn={turn} email={user?.email ?? ''} />
                ))}

                <AnimatePresence>
                  {pending && (
                    <>
                      <Message
                        turn={{ role: 'learner', text: pending }}
                        email={user?.email ?? ''}
                      />
                      <motion.div
                        initial={{ opacity: 0, y: 6 }}
                        animate={{ opacity: 1, y: 0 }}
                        exit={{ opacity: 0 }}
                        className="flex gap-3"
                      >
                        <TutorAvatar />
                        {streamed ? (
                          <div className="min-w-0 flex-1 overflow-hidden">
                            <Markdown>{streamed}</Markdown>
                          </div>
                        ) : (
                          <div className="flex h-8 items-center">
                            <TypingDots />
                          </div>
                        )}
                      </motion.div>
                    </>
                  )}
                </AnimatePresence>
              </div>
            )}

            <div ref={bottomRef} className="h-px" />
          </div>
        </div>

        {!isDone && (
          <div className="border-t border-border bg-surface/85 backdrop-blur-xl">
            <div className="mx-auto w-full max-w-3xl px-4 pt-3 pb-safe sm:px-6">
              <div className="flex items-end gap-2 rounded-2xl border border-border bg-bg p-2 transition-colors focus-within:border-accent focus-within:ring-4 focus-within:ring-accent/12">
                <textarea
                  ref={composerRef}
                  rows={1}
                  value={draft}
                  onChange={(event) => {
                    setDraft(event.target.value)

                    const element = event.target
                    element.style.height = 'auto'
                    element.style.height = `${Math.min(element.scrollHeight, 160)}px`
                  }}
                  onKeyDown={(event) => {
                    if (event.key === 'Enter' && !event.shiftKey) {
                      event.preventDefault()
                      submit(draft)
                    }
                  }}
                  placeholder="Ask a question, or tell your tutor what you did…"
                  aria-label="Message the tutor"
                  className="max-h-40 min-w-0 flex-1 resize-none bg-transparent px-2 py-1.5 text-[15px] leading-relaxed text-text placeholder:text-text-subtle focus:outline-none"
                />

                {streaming ? (
                  <Button
                    size="icon"
                    variant="secondary"
                    aria-label="Stop generating"
                    onClick={stop}
                    className="shrink-0 rounded-xl"
                  >
                    <Square className="size-3.5" strokeWidth={3} />
                  </Button>
                ) : (
                  <Button
                    size="icon"
                    aria-label="Send message"
                    disabled={!draft.trim()}
                    onClick={() => submit(draft)}
                    className="shrink-0 rounded-xl"
                  >
                    <ArrowUp className="size-4" strokeWidth={2.5} />
                  </Button>
                )}
              </div>

              <p className="px-1 pt-1.5 text-[11px] text-text-subtle">
                Enter to send · Shift + Enter for a new line
              </p>
            </div>
          </div>
        )}
      </section>

      <aside className="hidden min-h-0 overflow-y-auto overscroll-contain border-l border-border bg-surface/40 lg:block">
        <TaskPanel
          topicId={topicId}
          readOnly={isDone}
          onAskTutor={submit}
          onReviewed={() => {
            void queryClient.invalidateQueries({ queryKey: ['transcript', topicId] })
            void queryClient.invalidateQueries({ queryKey: ['topic', topicId] })
          }}
        />
      </aside>

      <Modal
        open={showTasks}
        onClose={() => setShowTasks(false)}
        title="Tasks"
        className="sm:max-w-md"
      >
        <TaskPanel
          topicId={topicId}
          readOnly={isDone}
          onAskTutor={(text) => {
            setShowTasks(false)
            submit(text)
          }}
        />
      </Modal>
    </div>
  )
}

function Message({ turn, email }: { turn: TutorTurn; email: string }) {
  const isLearner = turn.role === 'learner'

  return (
    <motion.div
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.28, ease: [0.22, 1, 0.36, 1] }}
      className={cn('flex gap-3', isLearner && 'justify-end')}
    >
      {!isLearner && <TutorAvatar />}

      <div
        className={cn(
          'min-w-0',
          isLearner
            ? 'max-w-[85%] overflow-hidden rounded-2xl rounded-br-md bg-elevated px-4 py-2.5 text-[15px] leading-relaxed sm:max-w-[75%]'
            : 'flex-1 overflow-hidden',
        )}
      >
        {isLearner ? (
          <p className="whitespace-pre-wrap break-words text-pretty">{turn.text}</p>
        ) : (
          <Markdown>{turn.text}</Markdown>
        )}
      </div>

      {isLearner && (
        <div className="mt-0.5 grid size-8 shrink-0 place-items-center rounded-full bg-elevated text-[11px] font-semibold text-text-muted">
          {initialsFrom(email)}
        </div>
      )}
    </motion.div>
  )
}

function TutorAvatar() {
  return (
    <div className="mt-0.5 grid size-8 shrink-0 place-items-center rounded-full bg-accent text-accent-fg">
      <GraduationCap className="size-4" strokeWidth={2.2} />
    </div>
  )
}

function Welcome({ onPick, disabled }: { onPick: (text: string) => void; disabled: boolean }) {
  return (
    <motion.div
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, ease: [0.22, 1, 0.36, 1] }}
      className="flex flex-col items-center py-10 text-center sm:py-16"
    >
      <div className="grid size-12 place-items-center rounded-2xl bg-accent text-accent-fg shadow-lg shadow-accent/20">
        <GraduationCap className="size-6" strokeWidth={2.2} />
      </div>
      <h2 className="mt-5 text-lg font-semibold tracking-tight">Ready when you are</h2>
      <p className="mt-1.5 max-w-sm text-sm leading-relaxed text-text-muted text-pretty">
        Your tutor knows this topic, what you have covered, and what is in your project.
      </p>

      <div className="mt-7 flex w-full max-w-sm flex-col gap-2">
        {openers.map((opener) => (
          <button
            key={opener}
            disabled={disabled}
            onClick={() => onPick(opener)}
            className="rounded-xl border border-border bg-surface px-4 py-2.5 text-[14px] text-text-muted transition-all duration-150 hover:border-accent hover:bg-accent-soft/25 hover:text-text disabled:opacity-50"
          >
            {opener}
          </button>
        ))}
      </div>
    </motion.div>
  )
}

function ChatSkeleton() {
  return (
    <div className="space-y-6">
      <div className="flex gap-3">
        <Skeleton className="size-8 shrink-0 rounded-full" />
        <div className="flex-1 space-y-2">
          <Skeleton className="h-4 w-full max-w-md" />
          <Skeleton className="h-4 w-full max-w-sm" />
        </div>
      </div>
      <div className="flex justify-end">
        <Skeleton className="h-10 w-52 rounded-2xl" />
      </div>
      <div className="flex gap-3">
        <Skeleton className="size-8 shrink-0 rounded-full" />
        <div className="flex-1 space-y-2">
          <Skeleton className="h-4 w-full max-w-lg" />
          <Skeleton className="h-20 w-full rounded-xl" />
        </div>
      </div>
    </div>
  )
}
