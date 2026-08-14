import { memo, useState } from 'react'
import ReactMarkdown from 'react-markdown'
import { Check, Copy } from 'lucide-react'
import { cn } from '@/lib/utils'

export const Markdown = memo(function Markdown({ children }: { children: string }) {
  return (
    <div className="space-y-3 text-[15px] leading-[1.65] text-text">
      <ReactMarkdown
        components={{
          p: ({ children }) => <p className="text-pretty">{children}</p>,

          h1: ({ children }) => (
            <h3 className="pt-1 text-base font-semibold tracking-tight">{children}</h3>
          ),
          h2: ({ children }) => (
            <h3 className="pt-1 text-base font-semibold tracking-tight">{children}</h3>
          ),
          h3: ({ children }) => (
            <h4 className="pt-1 text-[15px] font-semibold tracking-tight">{children}</h4>
          ),

          ul: ({ children }) => (
            <ul className="ml-1 space-y-1.5 [&>li]:relative [&>li]:pl-4">{children}</ul>
          ),
          ol: ({ children }) => (
            <ol className="ml-1 list-inside list-decimal space-y-1.5 marker:text-text-subtle">
              {children}
            </ol>
          ),
          li: ({ children }) => (
            <li className="text-pretty before:absolute before:left-0 before:text-text-subtle before:content-['·']">
              {children}
            </li>
          ),

          strong: ({ children }) => <strong className="font-semibold">{children}</strong>,

          a: ({ children, href }) => (
            <a
              href={href}
              target="_blank"
              rel="noreferrer noopener"
              className="font-medium text-accent underline underline-offset-2"
            >
              {children}
            </a>
          ),

          blockquote: ({ children }) => (
            <blockquote className="border-l-2 border-border pl-3 text-text-muted">
              {children}
            </blockquote>
          ),

          code: ({ className, children }) => {
            const text = String(children).replace(/\n$/, '')

            const isBlock = className?.startsWith('language-') || text.includes('\n')

            if (!isBlock) {
              return (
                <code className="rounded-md border border-border bg-elevated px-1.5 py-0.5 font-mono text-[0.87em]">
                  {children}
                </code>
              )
            }

            return <CodeBlock language={className?.replace('language-', '')} code={text} />
          },

          pre: ({ children }) => <>{children}</>,
        }}
      >
        {children}
      </ReactMarkdown>
    </div>
  )
})

function CodeBlock({ language, code }: { language?: string; code: string }) {
  const [copied, setCopied] = useState(false)

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(code)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {
    }
  }

  return (
    <div className="group/code relative overflow-hidden rounded-xl border border-border bg-bg">
      <div className="flex items-center justify-between border-b border-border bg-elevated/60 py-1.5 pl-3.5 pr-1.5">
        <span className="font-mono text-[11px] uppercase tracking-wider text-text-subtle">
          {language || 'code'}
        </span>
        <button
          onClick={copy}
          aria-label={copied ? 'Copied' : 'Copy code'}
          className={cn(
            'flex items-center gap-1.5 rounded-md px-2 py-1 text-[11px] font-medium transition-colors',
            copied ? 'text-accent' : 'text-text-subtle hover:bg-bg hover:text-text',
          )}
        >
          {copied ? <Check className="size-3" /> : <Copy className="size-3" />}
          {copied ? 'Copied' : 'Copy'}
        </button>
      </div>
      <pre className="overflow-x-auto p-3.5">
        <code className="font-mono text-[13px] leading-relaxed">{code}</code>
      </pre>
    </div>
  )
}
