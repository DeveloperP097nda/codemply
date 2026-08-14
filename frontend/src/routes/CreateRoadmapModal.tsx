import { useState } from 'react'
import { useNavigate } from 'react-router'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { AnimatePresence, motion } from 'motion/react'
import { ArrowLeft, ArrowRight, FileText, Lightbulb, Sparkles, Wand2 } from 'lucide-react'
import {
  api,
  ApiError,
  type GapAnalysis,
  type LearnerStage,
  type ProjectMode,
  type TeachingStyle,
} from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Input, Textarea } from '@/components/ui/Input'
import { Modal } from '@/components/ui/Modal'
import { Badge } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'
import { ChoiceCards } from '@/components/ChoiceCards'
import { ResumeDropzone } from '@/components/ResumeDropzone'
import { cn } from '@/lib/utils'

type Mode = 'goal' | 'resume'

type Step = 'skill' | 'stage' | 'goal' | 'project'

const steps: Step[] = ['skill', 'stage', 'goal', 'project']

const suggestions = ['React', 'TypeScript', 'System design', 'Rust', 'Kubernetes', 'PostgreSQL']

const stages = [
  { value: 'Beginner', label: 'New to it', description: 'Start from the fundamentals.' },
  { value: 'Some', label: 'Some experience', description: 'I know the basics, not the depth.' },
  { value: 'Experienced', label: 'Experienced', description: 'Skip ahead. Go deep quickly.' },
] as const satisfies readonly { value: LearnerStage; label: string; description: string }[]

const styles = [
  { value: 'MoreCode', label: 'Mostly code', description: 'Short explanations, then build.' },
  { value: 'Balanced', label: 'Balanced', description: 'Explain it, then build it.' },
  { value: 'MoreTheory', label: 'More theory', description: 'I want to understand why first.' },
] as const satisfies readonly { value: TeachingStyle; label: string; description: string }[]

const projectModes = [
  {
    value: 'FromScratch',
    label: 'Walk me through setup',
    description: 'The tutor starts with installing tools and creating the project.',
  },
  {
    value: 'Scaffold',
    label: 'Set it up for me',
    description: 'Skip the setup. Start from a running app and learn by changing it.',
  },
  {
    value: 'Existing',
    label: 'I have a project',
    description: 'The tutor reads it first, then teaches against your code.',
  },
] as const satisfies readonly { value: ProjectMode; label: string; description: string }[]

export function CreateRoadmapModal({ open, onClose }: { open: boolean; onClose: () => void }) {
  const [mode, setMode] = useState<Mode>('goal')
  const [step, setStep] = useState<Step>('skill')

  const [topic, setTopic] = useState('')
  const [context, setContext] = useState('')
  const [stage, setStage] = useState<LearnerStage>('Beginner')
  const [style, setStyle] = useState<TeachingStyle>('Balanced')
  const [buildGoal, setBuildGoal] = useState('')
  const [projectMode, setProjectMode] = useState<ProjectMode>('FromScratch')
  const [projectPath, setProjectPath] = useState('')

  const [resume, setResume] = useState('')
  const [resumeFile, setResumeFile] = useState<string>()
  const [analysis, setAnalysis] = useState<GapAnalysis>()

  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const toast = useToast()

  const reset = () => {
    setMode('goal')
    setStep('skill')
    setTopic('')
    setContext('')
    setStage('Beginner')
    setStyle('Balanced')
    setBuildGoal('')
    setProjectMode('FromScratch')
    setProjectPath('')
    setResume('')
    setResumeFile(undefined)
    setAnalysis(undefined)
  }

  const close = () => {
    onClose()

    setTimeout(reset, 250)
  }

  const ideas = useMutation({
    mutationFn: () => api.buildIdeas(topic.trim(), stage),
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not fetch ideas',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const analyze = useMutation({
    mutationFn: () => api.analyzeGaps(resume.trim()),
    onSuccess: setAnalysis,
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not analyse that resume',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const create = useMutation({
    mutationFn: (skill: string) =>
      api.createRoadmap({
        topic: skill,
        context: context.trim() || undefined,
        sourceType: analysis ? 'Resume' : 'Manual',
        stage,
        style,
        buildGoal: buildGoal.trim() || undefined,
        projectMode,
        projectPath: projectPath.trim() || undefined,
      }),
    onSuccess: async (roadmap) => {
      await queryClient.invalidateQueries({ queryKey: ['roadmaps'] })
      toast({ tone: 'success', title: `Roadmap ready — ${roadmap.topics.length} topics` })
      close()
      navigate(`/app/roadmaps/${roadmap.id}`)
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not build that roadmap',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const busy = create.isPending || analyze.isPending
  const index = steps.indexOf(step)

  const canAdvance =
    step === 'skill'
      ? topic.trim().length >= 2
      : step === 'project'
        ? projectMode !== 'Existing' || projectPath.trim().length > 0
        : true

  const back = () => setStep(steps[Math.max(index - 1, 0)])
  const next = () => setStep(steps[Math.min(index + 1, steps.length - 1)])

  return (
    <Modal
      open={open}
      onClose={close}
      dismissable={!busy}
      title="New roadmap"
      description={
        mode === 'resume'
          ? 'Paste your resume and we will suggest what to close.'
          : 'A few questions so the tutor teaches you and not a generic beginner.'
      }
    >
      {create.isPending ? (
        <BuildingState />
      ) : (
        <div className="space-y-5">
          <div role="tablist" className="flex gap-1 rounded-xl bg-bg p-1">
            {(
              [
                { id: 'goal', label: 'I know what I want', icon: Wand2 },
                { id: 'resume', label: 'Analyse my resume', icon: FileText },
              ] as const
            ).map((item) => (
              <button
                key={item.id}
                role="tab"
                aria-selected={mode === item.id}
                onClick={() => setMode(item.id)}
                className={cn(
                  'flex flex-1 items-center justify-center gap-1.5 rounded-lg px-3 py-2 text-[13px] font-medium transition-colors duration-150',
                  mode === item.id
                    ? 'bg-surface text-text shadow-sm'
                    : 'text-text-muted hover:text-text',
                )}
              >
                <item.icon className="size-3.5" />
                <span className="truncate">{item.label}</span>
              </button>
            ))}
          </div>

          {mode === 'goal' ? (
            <>
              <div className="flex gap-1">
                {steps.map((candidate, position) => (
                  <span
                    key={candidate}
                    className={cn(
                      'h-1 flex-1 rounded-full transition-colors duration-200',
                      position <= index ? 'bg-accent' : 'bg-elevated',
                    )}
                  />
                ))}
              </div>

              <AnimatePresence mode="wait" initial={false}>
                <motion.div
                  key={step}
                  initial={{ opacity: 0, x: 12 }}
                  animate={{ opacity: 1, x: 0 }}
                  exit={{ opacity: 0, x: -12 }}
                  transition={{ duration: 0.18 }}
                  className="space-y-4"
                >
                  {step === 'skill' && (
                    <>
                      <Input
                        label="What do you want to learn?"
                        placeholder="React, distributed systems, Rust…"
                        autoFocus
                        value={topic}
                        onChange={(event) => setTopic(event.target.value)}
                        onKeyDown={(event) => {
                          if (event.key === 'Enter' && canAdvance) {
                            event.preventDefault()
                            next()
                          }
                        }}
                      />

                      <div className="flex flex-wrap gap-1.5">
                        {suggestions.map((item) => (
                          <button
                            key={item}
                            type="button"
                            onClick={() => setTopic(item)}
                            className="rounded-lg border border-border bg-surface px-2.5 py-1 text-[12px] text-text-muted transition-colors hover:border-border-strong hover:text-text"
                          >
                            {item}
                          </button>
                        ))}
                      </div>
                    </>
                  )}

                  {step === 'stage' && (
                    <>
                      <ChoiceCards
                        legend={`Where are you with ${topic.trim() || 'this'}?`}
                        value={stage}
                        choices={stages}
                        onChange={setStage}
                      />
                      <ChoiceCards
                        legend="How should the tutor teach?"
                        value={style}
                        choices={styles}
                        onChange={setStyle}
                      />
                    </>
                  )}

                  {step === 'goal' && (
                    <>
                      <Textarea
                        label="What do you want to build with it?"
                        hint="The roadmap is built around this, so the code you write is one real project."
                        placeholder="A dashboard that shows my team's deploy history."
                        rows={3}
                        value={buildGoal}
                        onChange={(event) => setBuildGoal(event.target.value)}
                      />

                      <div>
                        <Button
                          type="button"
                          variant="secondary"
                          size="sm"
                          loading={ideas.isPending}
                          onClick={() => ideas.mutate()}
                        >
                          <Lightbulb className="size-3.5" />
                          Suggest something
                        </Button>

                        {ideas.data && (
                          <ul className="mt-3 space-y-1.5">
                            {ideas.data.map((idea) => (
                              <li key={idea.title}>
                                <button
                                  type="button"
                                  onClick={() => setBuildGoal(`${idea.title} — ${idea.description}`)}
                                  className="group w-full rounded-xl border border-border bg-surface px-3.5 py-3 text-left transition-all duration-150 hover:border-accent hover:bg-accent-soft/25"
                                >
                                  <span className="block text-[13px] font-medium">{idea.title}</span>
                                  <span className="mt-0.5 block text-[12px] leading-relaxed text-text-muted text-pretty">
                                    {idea.description}
                                  </span>
                                  <span className="mt-1.5 block text-[11px] text-text-subtle text-pretty">
                                    Teaches: {idea.teaches}
                                  </span>
                                </button>
                              </li>
                            ))}
                          </ul>
                        )}
                      </div>

                      <Textarea
                        label="Anything else the tutor should know?"
                        hint="Optional."
                        placeholder="I write JavaScript daily but have never used a component framework."
                        rows={2}
                        value={context}
                        onChange={(event) => setContext(event.target.value)}
                      />
                    </>
                  )}

                  {step === 'project' && (
                    <>
                      <ChoiceCards
                        legend="Where will you write the code?"
                        value={projectMode}
                        choices={projectModes}
                        onChange={setProjectMode}
                      />

                      {projectMode !== 'None' && (
                        <Input
                          label={
                            projectMode === 'Existing' ? 'Project folder' : 'Folder to build in'
                          }
                          hint="The companion agent watches this folder. You can set it later."
                          placeholder="C:\\dev\\my-project"
                          spellCheck={false}
                          className="font-mono text-[13px]"
                          value={projectPath}
                          onChange={(event) => setProjectPath(event.target.value)}
                        />
                      )}
                    </>
                  )}
                </motion.div>
              </AnimatePresence>

              <div className="flex gap-2">
                {index > 0 && (
                  <Button variant="secondary" onClick={back}>
                    <ArrowLeft className="size-4" />
                  </Button>
                )}

                {step === 'project' ? (
                  <Button
                    size="lg"
                    className="flex-1"
                    disabled={!canAdvance}
                    onClick={() => create.mutate(topic.trim())}
                  >
                    Build my roadmap
                    <ArrowRight className="size-4" />
                  </Button>
                ) : (
                  <Button size="lg" className="flex-1" disabled={!canAdvance} onClick={next}>
                    Continue
                    <ArrowRight className="size-4" />
                  </Button>
                )}
              </div>
            </>
          ) : analysis ? (
            <AnalysisResult
              analysis={analysis}
              onPick={(skill) => {
                setTopic(skill)
                setContext(`From their resume — strengths: ${analysis.strengths.join(', ')}.`)
                setMode('goal')
                setStep('stage')
              }}
              onBack={() => setAnalysis(undefined)}
            />
          ) : (
            <div className="space-y-4">
              <ResumeDropzone
                fileName={resumeFile}
                onExtracted={(text, name) => {
                  setResume(text)
                  setResumeFile(name)
                }}
                onClear={() => {
                  setResume('')
                  setResumeFile(undefined)
                }}
              />

              <div className="flex items-center gap-3">
                <span className="h-px flex-1 bg-border" />
                <span className="text-[12px] text-text-subtle">or paste it</span>
                <span className="h-px flex-1 bg-border" />
              </div>

              <Textarea
                label="Resume text"
                hint="Only the text is sent, and it goes to your own model."
                placeholder="Experience&#10;Senior Engineer, Acme (2022–present)…"
                rows={resumeFile ? 4 : 8}
                value={resume}
                onChange={(event) => {
                  setResume(event.target.value)
                  setResumeFile(undefined)
                }}
              />
              <Button
                size="lg"
                className="w-full"
                loading={analyze.isPending}
                disabled={resume.trim().length < 100}
                onClick={() => analyze.mutate()}
              >
                <Sparkles className="size-4" />
                Find my gaps
              </Button>
              {resume.trim().length > 0 && resume.trim().length < 100 && (
                <p className="text-[12px] text-text-subtle">
                  Add a little more — at least 100 characters.
                </p>
              )}
            </div>
          )}
        </div>
      )}
    </Modal>
  )
}

function AnalysisResult({
  analysis,
  onPick,
  onBack,
}: {
  analysis: GapAnalysis
  onPick: (skill: string) => void
  onBack: () => void
}) {
  const toneFor = (priority: string) =>
    priority.toLowerCase() === 'high'
      ? 'danger'
      : priority.toLowerCase() === 'medium'
        ? 'warning'
        : 'neutral'

  return (
    <div className="space-y-5">
      {analysis.strengths.length > 0 && (
        <section>
          <h3 className="text-[13px] font-medium text-text-muted">What you already have</h3>
          <div className="mt-2 flex flex-wrap gap-1.5">
            {analysis.strengths.map((item) => (
              <Badge key={item} tone="success">
                {item}
              </Badge>
            ))}
          </div>
        </section>
      )}

      {analysis.gaps.length > 0 && (
        <section>
          <h3 className="text-[13px] font-medium text-text-muted">Gaps worth closing</h3>
          <ul className="mt-2 space-y-2">
            {analysis.gaps.map((gap) => (
              <li key={gap.skill} className="rounded-xl border border-border bg-bg p-3">
                <div className="flex items-start justify-between gap-3">
                  <span className="text-sm font-medium">{gap.skill}</span>
                  <Badge tone={toneFor(gap.priority)}>{gap.priority}</Badge>
                </div>
                <p className="mt-1 text-[13px] leading-relaxed text-text-muted text-pretty">
                  {gap.rationale}
                </p>
              </li>
            ))}
          </ul>
        </section>
      )}

      <section>
        <h3 className="text-[13px] font-medium text-text-muted">Start a roadmap for</h3>
        <div className="mt-2 space-y-1.5">
          {analysis.suggestedRoadmapTopics.map((skill) => (
            <button
              key={skill}
              onClick={() => onPick(skill)}
              className="group flex w-full items-center justify-between gap-3 rounded-xl border border-border bg-surface px-3.5 py-3 text-left transition-all duration-150 hover:border-accent hover:bg-accent-soft/25"
            >
              <span className="text-sm font-medium">{skill}</span>
              <ArrowRight className="size-4 shrink-0 text-text-subtle transition-transform duration-150 group-hover:translate-x-0.5 group-hover:text-accent" />
            </button>
          ))}
        </div>
      </section>

      <Button variant="ghost" size="sm" onClick={onBack} className="w-full">
        Analyse a different resume
      </Button>
    </div>
  )
}

function BuildingState() {
  return (
    <div className="flex flex-col items-center py-10 text-center">
      <div className="relative grid size-14 place-items-center">
        <span className="absolute inset-0 animate-ping rounded-2xl bg-accent/20" />
        <span className="relative grid size-14 place-items-center rounded-2xl border border-border bg-surface">
          <Sparkles className="size-6 text-accent" />
        </span>
      </div>
      <h3 className="mt-6 text-[15px] font-medium">Designing your curriculum</h3>
      <p className="mt-1.5 max-w-xs text-[13px] leading-relaxed text-text-muted text-pretty">
        Working out the right order to build this in. This usually takes fifteen to thirty seconds.
      </p>
    </div>
  )
}
