import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { motion } from 'motion/react'
import { Check, Sparkles, X } from 'lucide-react'
import { api, ApiError, type LearningTask, type QuizQuestion } from '@/lib/api'
import { cn } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Textarea } from '@/components/ui/Input'
import { Modal } from '@/components/ui/Modal'
import { Skeleton } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

export function QuizDialog({
  task,
  topicId,
  onClose,
}: {
  task: LearningTask | null
  topicId: string
  onClose: () => void
}) {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [draft, setDraft] = useState('')

  const taskId = task?.id

  const { data: questions, isPending } = useQuery({
    queryKey: ['quiz', taskId],
    queryFn: () => api.getQuiz(taskId!),
    enabled: Boolean(taskId),
  })

  const write = (next: QuizQuestion[]) => queryClient.setQueryData(['quiz', taskId], next)

  const generate = useMutation({
    mutationFn: () => api.generateQuiz(taskId!),
    onSuccess: write,
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not write the questions',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const current = questions?.find((question) => question.answer === null)

  const answer = useMutation({
    mutationFn: (text: string) => api.answerQuiz(current!.id, text),
    onSuccess: async (result) => {
      setDraft('')

      write(
        (questions ?? []).map((question) =>
          question.id === result.question.id ? result.question : question,
        ),
      )

      await queryClient.invalidateQueries({ queryKey: ['tasks', topicId] })
      await queryClient.invalidateQueries({ queryKey: ['roadmap'] })

      if (result.taskStatus === 'Completed') {
        toast({ tone: 'success', title: 'Task complete', description: 'You knew it cold.' })
      }
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not grade that',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const answered = questions?.filter((question) => question.answer !== null) ?? []

  return (
    <Modal
      open={task !== null}
      onClose={onClose}
      dismissable={!answer.isPending && !generate.isPending}
      title="Check your understanding"
      description={task?.description}
    >
      {isPending ? (
        <div className="space-y-3">
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-24 w-full" />
        </div>
      ) : !questions?.length ? (
        <div className="text-center">
          <p className="text-[13px] leading-relaxed text-text-muted text-pretty">
            Your tutor will ask two or three questions about why this works, not what it does.
          </p>
          <Button
            className="mt-4 w-full"
            loading={generate.isPending}
            onClick={() => generate.mutate()}
          >
            <Sparkles className="size-4" />
            Ask me
          </Button>
        </div>
      ) : (
        <div className="space-y-4">
          {answered.map((question) => (
            <Answered key={question.id} question={question} />
          ))}

          {current ? (
            <motion.div
              key={current.id}
              initial={{ opacity: 0, y: 8 }}
              animate={{ opacity: 1, y: 0 }}
              className="space-y-3"
            >
              <p className="text-[14px] leading-relaxed text-pretty">{current.question}</p>

              <Textarea
                label="Your answer"
                hint="Two or three sentences. Your own words are fine."
                rows={4}
                value={draft}
                onChange={(event) => setDraft(event.target.value)}
              />

              <Button
                className="w-full"
                loading={answer.isPending}
                disabled={draft.trim().length < 10}
                onClick={() => answer.mutate(draft.trim())}
              >
                Submit answer
              </Button>
            </motion.div>
          ) : (
            <div className="rounded-xl border border-border bg-bg p-4 text-center">
              <p className="text-[13px] font-medium">
                {answered.every((question) => question.isCorrect)
                  ? 'All correct.'
                  : 'Some of those need another look.'}
              </p>
              <Button
                variant="secondary"
                size="sm"
                className="mt-3"
                loading={generate.isPending}
                onClick={() => generate.mutate()}
              >
                Ask me more
              </Button>
            </div>
          )}
        </div>
      )}
    </Modal>
  )
}

function Answered({ question }: { question: QuizQuestion }) {
  return (
    <div
      className={cn(
        'rounded-xl border p-3.5',
        question.isCorrect
          ? 'border-success/25 bg-success/8'
          : 'border-warning/25 bg-warning/8',
      )}
    >
      <div className="flex items-start gap-2">
        <span
          className={cn(
            'mt-0.5 grid size-4 shrink-0 place-items-center rounded-full',
            question.isCorrect ? 'bg-success text-white' : 'bg-warning text-white',
          )}
        >
          {question.isCorrect ? (
            <Check className="size-2.5" strokeWidth={4} />
          ) : (
            <X className="size-2.5" strokeWidth={4} />
          )}
        </span>
        <p className="text-[13px] leading-relaxed text-pretty">{question.question}</p>
      </div>

      <p className="mt-2 pl-6 text-[13px] italic leading-relaxed text-text-muted text-pretty">
        {question.answer}
      </p>

      {question.feedback && (
        <p className="mt-2 pl-6 text-[13px] leading-relaxed text-pretty">{question.feedback}</p>
      )}
    </div>
  )
}
