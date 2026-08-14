import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Swords } from 'lucide-react'
import { api, ApiError, type ChallengeLevel } from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'
import { ChoiceCards } from '@/components/ChoiceCards'

const levels = [
  {
    value: 'Intermediate',
    label: 'Intermediate',
    description: 'One clear requirement, a known approach.',
  },
  {
    value: 'Moderate',
    label: 'Moderate',
    description: 'Touches several parts. The obvious approach has a cost.',
  },
  {
    value: 'Hard',
    label: 'Hard',
    description: 'Conflicts with something you assumed. Rethink, not extend.',
  },
] as const satisfies readonly { value: ChallengeLevel; label: string; description: string }[]

export function ChallengeCard({
  roadmapId,
  allDone,
}: {
  roadmapId: string
  allDone: boolean
}) {
  const [level, setLevel] = useState<ChallengeLevel>('Intermediate')

  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const toast = useToast()

  const create = useMutation({
    mutationFn: () => api.createChallenge(roadmapId, level),
    onSuccess: async (result) => {
      await queryClient.invalidateQueries({ queryKey: ['roadmap', roadmapId] })
      await queryClient.invalidateQueries({ queryKey: ['tasks', result.topicId] })

      toast({ tone: 'success', title: 'Challenge set' })
      navigate(`/app/topics/${result.topicId}`)
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not set a challenge',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 className="text-[15px] font-medium">Challenge me</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            {allDone
              ? 'You have finished the roadmap. These are the things this technology actually gets used for at work.'
              : 'Available once you finish the roadmap. Real work, not exercises.'}
          </p>
        </div>
        <Swords className="size-4 shrink-0 text-text-subtle" />
      </div>

      {allDone && (
        <div className="mt-5 space-y-4">
          <ChoiceCards
            legend="How hard?"
            value={level}
            choices={levels}
            onChange={setLevel}
            columns={3}
          />

          <Button
            className="w-full"
            loading={create.isPending}
            onClick={() => create.mutate()}
          >
            <Swords className="size-4" />
            Give me one
          </Button>
        </div>
      )}
    </Card>
  )
}
