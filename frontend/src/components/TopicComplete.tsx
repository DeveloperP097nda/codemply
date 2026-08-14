import { useState } from 'react'
import { Link } from 'react-router'
import { motion } from 'motion/react'
import { ArrowRight, BookOpen, PartyPopper, RotateCcw } from 'lucide-react'
import type { TopicDetail } from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Modal } from '@/components/ui/Modal'
import { Markdown } from '@/components/Markdown'

export function TopicComplete({
  topic,
  onReopen,
  reopening,
}: {
  topic: TopicDetail
  onReopen: () => void
  reopening: boolean
}) {
  const [showSheet, setShowSheet] = useState(false)

  return (
    <motion.div
      initial={{ opacity: 0, y: 10 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.35, ease: [0.22, 1, 0.36, 1] }}
      className="mx-auto max-w-md py-10 text-center sm:py-14"
    >
      <div className="mx-auto grid size-12 place-items-center rounded-2xl bg-accent text-accent-fg shadow-lg shadow-accent/20">
        <PartyPopper className="size-6" strokeWidth={2.2} />
      </div>

      <h2 className="mt-5 text-lg font-semibold tracking-tight">{topic.title} is done</h2>
      <p className="mt-1.5 text-sm leading-relaxed text-text-muted text-pretty">
        You passed every task your tutor set. Topic {topic.position} of {topic.topicCount}.
      </p>

      <div className="mt-6 flex flex-col gap-2">
        {topic.cheatsheet && (
          <Button variant="secondary" onClick={() => setShowSheet(true)}>
            <BookOpen className="size-4" />
            Open the cheatsheet
          </Button>
        )}

        {topic.nextTopicId ? (
          <Link to={`/app/topics/${topic.nextTopicId}`}>
            <Button size="lg" className="w-full">
              Next topic
              <ArrowRight className="size-4" />
            </Button>
          </Link>
        ) : (
          <Link to={`/app/roadmaps/${topic.roadmapId}`}>
            <Button size="lg" className="w-full">
              Back to the roadmap
              <ArrowRight className="size-4" />
            </Button>
          </Link>
        )}

        <Button variant="ghost" size="sm" loading={reopening} onClick={onReopen}>
          <RotateCcw className="size-3.5" />
          Reopen this topic
        </Button>
      </div>

      <Modal
        open={showSheet}
        onClose={() => setShowSheet(false)}
        title={`${topic.title} — cheatsheet`}
        description="What you used here, so you never have to work it out twice."
        className="sm:max-w-2xl"
      >
        <Markdown>{topic.cheatsheet ?? ''}</Markdown>
      </Modal>
    </motion.div>
  )
}
