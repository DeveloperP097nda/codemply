import { Link } from 'react-router'
import { motion } from 'motion/react'
import { ArrowRight, Code2, GitBranch, MessageSquareCode, ShieldCheck } from 'lucide-react'
import { Button } from '@/components/ui/Button'
import { Logo } from '@/components/layout/AppShell'
import { ThemeToggle } from '@/components/ThemeToggle'

const features = [
  {
    icon: GitBranch,
    title: 'A roadmap built for you',
    body: 'Say what you want to learn — or paste your resume and let it find the gaps. You get an ordered curriculum, not a playlist.',
  },
  {
    icon: Code2,
    title: 'You write the code',
    body: 'Every topic ends in something you build in your own editor, in your own project. No sandbox toys.',
  },
  {
    icon: MessageSquareCode,
    title: 'A tutor that remembers',
    body: 'It tracks what you understood, what you skipped, and what you keep getting wrong — and teaches around it.',
  },
  {
    icon: ShieldCheck,
    title: 'Your key, your data',
    body: 'Bring your own API key. It is encrypted at rest and never leaves your account.',
  },
]

export function Landing() {
  return (
    <div className="min-h-dvh bg-bg">
      <header className="mx-auto flex max-w-6xl items-center justify-between px-5 py-5 sm:px-8">
        <div className="flex items-center gap-2.5">
          <Logo className="size-7" />
          <span className="text-[15px] font-semibold tracking-tight">Codemply</span>
        </div>
        <div className="flex items-center gap-3">
          <div className="hidden sm:block">
            <ThemeToggle />
          </div>
          <Link to="/signin">
            <Button variant="ghost" size="sm">
              Sign in
            </Button>
          </Link>
        </div>
      </header>

      <main className="mx-auto max-w-6xl px-5 sm:px-8">
        <section className="py-16 sm:py-24 lg:py-32">
          <motion.div
            initial={{ opacity: 0, y: 16 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.6, ease: [0.22, 1, 0.36, 1] }}
            className="max-w-3xl"
          >
            <span className="inline-flex items-center gap-2 rounded-full border border-border bg-surface px-3 py-1 text-[13px] text-text-muted">
              <span className="size-1.5 rounded-full bg-accent" />
              Bring your own API key
            </span>

            <h1 className="mt-6 text-4xl font-semibold leading-[1.08] tracking-tight text-balance sm:text-6xl lg:text-7xl">
              Stop watching tutorials.
              <span className="block text-text-subtle">Start being taught.</span>
            </h1>

            <p className="mt-6 max-w-xl text-base leading-relaxed text-text-muted text-pretty sm:text-lg">
              Codemply builds you a real curriculum, sets tasks in your own codebase, and checks that
              you actually understood them — the way a good mentor would.
            </p>

            <div className="mt-9 flex flex-col gap-3 sm:flex-row">
              <Link to="/signup" className="sm:w-auto">
                <Button size="lg" className="w-full sm:w-auto">
                  Start learning
                  <ArrowRight className="size-4" />
                </Button>
              </Link>
              <Link to="/signin" className="sm:w-auto">
                <Button size="lg" variant="secondary" className="w-full sm:w-auto">
                  I have an account
                </Button>
              </Link>
            </div>
          </motion.div>
        </section>

        <section className="grid gap-px overflow-hidden rounded-2xl border border-border bg-border sm:grid-cols-2">
          {features.map((feature, index) => (
            <motion.div
              key={feature.title}
              initial={{ opacity: 0, y: 12 }}
              whileInView={{ opacity: 1, y: 0 }}
              viewport={{ once: true, margin: '-60px' }}
              transition={{ duration: 0.45, delay: index * 0.06, ease: [0.22, 1, 0.36, 1] }}
              className="bg-surface p-6 sm:p-8"
            >
              <feature.icon className="size-5 text-accent" strokeWidth={2} />
              <h3 className="mt-4 text-[15px] font-medium">{feature.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-text-muted text-pretty">
                {feature.body}
              </p>
            </motion.div>
          ))}
        </section>

        <section className="py-20 text-center sm:py-28">
          <h2 className="text-2xl font-semibold tracking-tight text-balance sm:text-3xl">
            What do you want to be able to build?
          </h2>
          <p className="mx-auto mt-3 max-w-md text-sm text-text-muted text-pretty">
            Answer that and you have a roadmap in about a minute.
          </p>
          <Link to="/signup" className="mt-8 inline-block">
            <Button size="lg">
              Create your roadmap
              <ArrowRight className="size-4" />
            </Button>
          </Link>
        </section>
      </main>

      <footer className="border-t border-border">
        <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-3 px-5 py-6 text-[13px] text-text-subtle sm:flex-row sm:px-8">
          <span>© {new Date().getFullYear()} Codemply</span>
          <span>Built for people who learn by building.</span>
        </div>
      </footer>
    </div>
  )
}
