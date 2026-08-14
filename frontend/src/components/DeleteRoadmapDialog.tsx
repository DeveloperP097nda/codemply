import { useMutation, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { useToast } from '@/components/ui/Toast'

export type DeletableRoadmap = { id: string; topic: string }

export function DeleteRoadmapDialog({
  roadmap,
  onClose,
  onDeleted,
}: {
  roadmap: DeletableRoadmap | null
  onClose: () => void
  onDeleted?: () => void
}) {
  const queryClient = useQueryClient()
  const toast = useToast()

  const remove = useMutation({
    mutationFn: (id: string) => api.deleteRoadmap(id),
    onSuccess: async (_result, id) => {
      queryClient.removeQueries({ queryKey: ['roadmap', id] })
      await queryClient.invalidateQueries({ queryKey: ['roadmaps'] })

      onClose()
      toast({ tone: 'info', title: 'Roadmap deleted' })
      onDeleted?.()
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not delete that roadmap',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  return (
    <Modal
      open={roadmap !== null}
      onClose={onClose}
      dismissable={!remove.isPending}
      title={roadmap ? `Delete “${roadmap.topic}”?` : 'Delete roadmap?'}
      description="Its topics, your tutor conversations and everything the tutor remembers about this roadmap are removed. This cannot be undone."
    >
      <div className="flex gap-2">
        <Button
          variant="secondary"
          className="flex-1"
          disabled={remove.isPending}
          onClick={onClose}
        >
          Cancel
        </Button>
        <Button
          variant="danger"
          className="flex-1"
          loading={remove.isPending}
          onClick={() => roadmap && remove.mutate(roadmap.id)}
        >
          Delete roadmap
        </Button>
      </div>
    </Modal>
  )
}
