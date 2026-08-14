import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { FolderGit2, RefreshCw, Rocket, Save, Wifi, WifiOff } from 'lucide-react'
import { api, ApiError } from '@/lib/api'
import { relativeTime } from '@/lib/utils'
import { Button } from '@/components/ui/Button'
import { Input } from '@/components/ui/Input'
import { Badge, Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

export function ProjectCard({ roadmapId }: { roadmapId: string }) {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [path, setPath] = useState('')

  const { data: project } = useQuery({
    queryKey: ['project', roadmapId],
    queryFn: () => api.getProjectState(roadmapId),
    refetchInterval: 20_000,
  })

  useEffect(() => {
    if (project?.projectPath) setPath(project.projectPath)
  }, [project?.projectPath])

  const refresh = () => queryClient.invalidateQueries({ queryKey: ['project', roadmapId] })

  const savePath = useMutation({
    mutationFn: () => api.setProjectPath(roadmapId, path.trim()),
    onSuccess: async () => {
      await refresh()
      toast({ tone: 'success', title: 'Project folder set' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not save that path',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const scan = useMutation({
    mutationFn: () => api.scanProject(roadmapId),
    onSuccess: async () => {
      await refresh()
      toast({ tone: 'success', title: 'Your tutor has read the project' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not read the project',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const scaffold = useMutation({
    mutationFn: () => api.scaffoldProject(roadmapId),
    onSuccess: async (result) => {
      await refresh()
      toast({
        tone: 'success',
        title: `Wrote ${result.files.length} files`,
        description: `Run it with: ${result.runCommand}`,
      })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not set up the project',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const dirty = path.trim() !== (project?.projectPath ?? '')
  const ready = Boolean(project?.projectPath) && Boolean(project?.companionOnline)

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div className="min-w-0">
          <h2 className="text-[15px] font-medium">Project</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            The folder this roadmap builds in. Your tutor sets tasks against what is already here.
          </p>
        </div>

        <Badge tone={project?.companionOnline ? 'success' : 'neutral'}>
          {project?.companionOnline ? (
            <Wifi className="size-2.5" />
          ) : (
            <WifiOff className="size-2.5" />
          )}
          {project?.companionOnline ? 'Companion on' : 'Companion off'}
        </Badge>
      </div>

      <div className="mt-5 space-y-3">
        <div className="flex items-end gap-2">
          <div className="flex-1">
            <Input
              label="Folder"
              placeholder="C:\dev\my-project"
              spellCheck={false}
              className="font-mono text-[13px]"
              value={path}
              onChange={(event) => setPath(event.target.value)}
            />
          </div>
          <Button
            variant="secondary"
            loading={savePath.isPending}
            disabled={!dirty || path.trim().length === 0}
            onClick={() => savePath.mutate()}
          >
            <Save className="size-4" />
          </Button>
        </div>

        {project?.projectSummary ? (
          <div className="rounded-xl border border-border bg-bg p-3.5">
            <p className="flex items-center gap-1.5 text-[12px] font-medium text-text-muted">
              <FolderGit2 className="size-3" />
              What your tutor knows about this project
            </p>
            <p className="mt-1.5 text-[13px] leading-relaxed text-pretty">
              {project.projectSummary}
            </p>
            {project.summarisedAt && (
              <p className="mt-2 text-[11px] text-text-subtle">
                Read {relativeTime(project.summarisedAt)}
              </p>
            )}
          </div>
        ) : (
          <p className="text-[12px] text-text-subtle">
            Your tutor has not read this project yet.
          </p>
        )}

        <div className="flex flex-wrap gap-2">
          <Button
            variant="secondary"
            size="sm"
            loading={scan.isPending}
            disabled={!ready}
            onClick={() => scan.mutate()}
          >
            <RefreshCw className="size-3.5" />
            {project?.projectSummary ? 'Re-read the project' : 'Read my project'}
          </Button>

          <Button
            variant="secondary"
            size="sm"
            loading={scaffold.isPending}
            disabled={!ready}
            onClick={() => scaffold.mutate()}
          >
            <Rocket className="size-3.5" />
            Set up a starter project
          </Button>
        </div>

        {!ready && (
          <p className="text-[12px] text-text-subtle">
            {project?.projectPath
              ? 'Start the companion agent to use these.'
              : 'Set a folder first, then start the companion agent.'}
          </p>
        )}
      </div>
    </Card>
  )
}
