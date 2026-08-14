import { useRef, useState } from 'react'
import { FileText, Loader2, Upload, X } from 'lucide-react'
import { acceptedResumeTypes, extractResumeText, ResumeFileError } from '@/lib/resumeFile'
import { cn } from '@/lib/utils'

export function ResumeDropzone({
  fileName,
  onExtracted,
  onClear,
}: {
  fileName?: string
  onExtracted: (text: string, fileName: string) => void
  onClear: () => void
}) {
  const inputRef = useRef<HTMLInputElement>(null)

  const [dragging, setDragging] = useState(false)
  const [reading, setReading] = useState(false)
  const [problem, setProblem] = useState<string>()

  const handle = async (file: File | undefined) => {
    if (!file) return

    setProblem(undefined)
    setReading(true)

    try {
      onExtracted(await extractResumeText(file), file.name)
    } catch (error) {
      setProblem(
        error instanceof ResumeFileError ? error.message : 'That file could not be read.',
      )
    } finally {
      setReading(false)

      if (inputRef.current) inputRef.current.value = ''
    }
  }

  if (fileName) {
    return (
      <div className="flex items-center justify-between gap-3 rounded-xl border border-accent/40 bg-accent-soft/25 px-3.5 py-3">
        <span className="flex min-w-0 items-center gap-2.5">
          <FileText className="size-4 shrink-0 text-accent" />
          <span className="min-w-0">
            <span className="block truncate text-[13px] font-medium">{fileName}</span>
            <span className="block text-[12px] text-text-muted">Read on your device</span>
          </span>
        </span>

        <button
          type="button"
          onClick={onClear}
          aria-label="Remove file"
          className="shrink-0 rounded-lg p-1.5 text-text-subtle transition-colors hover:bg-elevated hover:text-text"
        >
          <X className="size-4" />
        </button>
      </div>
    )
  }

  return (
    <div>
      <button
        type="button"
        disabled={reading}
        onClick={() => inputRef.current?.click()}
        onDragOver={(event) => {
          event.preventDefault()
          setDragging(true)
        }}
        onDragLeave={() => setDragging(false)}
        onDrop={(event) => {
          event.preventDefault()
          setDragging(false)
          void handle(event.dataTransfer.files[0])
        }}
        className={cn(
          'flex w-full flex-col items-center gap-2 rounded-xl border border-dashed px-4 py-6 text-center transition-colors',
          dragging
            ? 'border-accent bg-accent-soft/30'
            : 'border-border bg-bg hover:border-border-strong',
          reading && 'cursor-wait opacity-70',
        )}
      >
        {reading ? (
          <Loader2 className="size-5 animate-spin text-text-subtle" />
        ) : (
          <Upload className="size-5 text-text-subtle" />
        )}

        <span className="text-[13px] font-medium">
          {reading ? 'Reading your resume…' : 'Drop your resume here, or browse'}
        </span>
        <span className="text-[12px] text-text-muted">
          PDF, DOCX or plain text. It is read on your device, never uploaded.
        </span>
      </button>

      <input
        ref={inputRef}
        type="file"
        accept={acceptedResumeTypes}
        className="hidden"
        onChange={(event) => void handle(event.target.files?.[0])}
      />

      {problem && (
        <p role="alert" className="mt-2 text-[13px] text-danger">
          {problem}
        </p>
      )}
    </div>
  )
}
