import { useEffect, useRef, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Headphones, Loader2, Mic, Radio, Square, Volume2, VolumeX } from 'lucide-react'
import { api } from '@/lib/api'
import { dictationSupported, startDictation } from '@/lib/dictation'
import { narrate, stopSpeaking } from '@/lib/narration'
import { cn } from '@/lib/utils'

export type VoiceMode = 'off' | 'listen' | 'handsFree'

export function useVoice({
  onTranscript,
  autoSend,
  onProblem,
}: {
  onTranscript: (text: string, send: boolean) => void
  autoSend: boolean
  onProblem?: (message: string) => void
}) {
  const [mode, setMode] = useState<VoiceMode>('off')
  const [speakReplies, setSpeakReplies] = useState(false)
  const [listening, setListening] = useState(false)
  const [interim, setInterim] = useState('')
  const [speaking, setSpeaking] = useState(false)

  const stopRef = useRef<(() => void) | undefined>(undefined)
  const modeRef = useRef(mode)

  modeRef.current = mode

  const { data: speechKey } = useQuery({
    queryKey: ['speech-key'],
    queryFn: api.getSpeechKey,
    staleTime: 5 * 60 * 1000,
  })

  const useAzure = Boolean(speechKey?.hasSpeechKey)

  const stopListening = () => {
    stopRef.current?.()
    stopRef.current = undefined
    setListening(false)
    setInterim('')
  }

  const listen = (continuous: boolean) => {
    if (stopRef.current) return

    setListening(true)

    stopRef.current = startDictation(
      {
        onInterim: setInterim,
        onFinal: (text) => {
          setInterim('')

          if (text) onTranscript(text, autoSend || modeRef.current === 'handsFree')
        },
        onError: (message, fatal) => {
          onProblem?.(message)

          if (fatal) {
            modeRef.current = 'off'
            setMode('off')
            stopListening()
          }
        },
        onEnd: () => {
          stopRef.current = undefined
          setListening(false)
          setInterim('')

          if (modeRef.current === 'handsFree') {
            window.setTimeout(() => {
              if (modeRef.current === 'handsFree') listen(true)
            }, 250)
          }
        },
      },
      continuous,
    )
  }

  const toggleMode = (next: VoiceMode) => {
    stopListening()
    stopSpeaking()
    setSpeaking(false)

    setMode(next)
    modeRef.current = next

    if (next === 'handsFree') {
      setSpeakReplies(true)
      listen(true)
    }
  }

  const speakReply = async (text: string) => {
    if (!speakReplies && modeRef.current !== 'handsFree') return

    stopListening()
    setSpeaking(true)

    try {
      await narrate(text, useAzure)
    } finally {
      setSpeaking(false)

      if (modeRef.current === 'handsFree') listen(true)
    }
  }

  useEffect(
    () => () => {
      stopRef.current?.()
      stopSpeaking()
    },
    [],
  )

  return {
    mode,
    listening,
    interim,
    speaking,
    speakReplies,
    supported: dictationSupported(),
    usingAzure: useAzure,
    setSpeakReplies,
    toggleMode,
    listen,
    stopListening,
    speakReply,
    stopSpeaking: () => {
      stopSpeaking()
      setSpeaking(false)
    },
  }
}

export function VoiceControls({ voice }: { voice: ReturnType<typeof useVoice> }) {
  const handsFree = voice.mode === 'handsFree'

  return (
    <div className="flex items-center gap-1">
      {voice.supported && (
        <button
          type="button"
          aria-label={voice.listening ? 'Stop listening' : 'Dictate a message'}
          aria-pressed={voice.listening}
          onClick={() => (voice.listening ? voice.stopListening() : voice.listen(false))}
          className={cn(
            'relative rounded-lg p-2 transition-colors',
            voice.listening
              ? 'bg-danger-soft text-danger'
              : 'text-text-subtle hover:bg-elevated hover:text-text',
          )}
        >
          {voice.listening && (
            <span className="absolute inset-0 animate-ping rounded-lg bg-danger/20" />
          )}
          <Mic className="relative size-4" />
        </button>
      )}

      <button
        type="button"
        aria-label={voice.speakReplies ? 'Mute the tutor' : 'Read replies aloud'}
        aria-pressed={voice.speakReplies}
        onClick={() => {
          if (voice.speaking) voice.stopSpeaking()

          voice.setSpeakReplies((current) => !current)
        }}
        className={cn(
          'rounded-lg p-2 transition-colors',
          voice.speakReplies
            ? 'bg-accent-soft text-accent-fg dark:text-text'
            : 'text-text-subtle hover:bg-elevated hover:text-text',
        )}
      >
        {voice.speaking ? (
          <Loader2 className="size-4 animate-spin" />
        ) : voice.speakReplies ? (
          <Volume2 className="size-4" />
        ) : (
          <VolumeX className="size-4" />
        )}
      </button>

      {voice.supported && (
        <button
          type="button"
          aria-label={handsFree ? 'Leave hands-free mode' : 'Start hands-free mode'}
          aria-pressed={handsFree}
          onClick={() => voice.toggleMode(handsFree ? 'off' : 'handsFree')}
          className={cn(
            'rounded-lg p-2 transition-colors',
            handsFree
              ? 'bg-accent text-accent-fg'
              : 'text-text-subtle hover:bg-elevated hover:text-text',
          )}
        >
          {handsFree ? <Radio className="size-4" /> : <Headphones className="size-4" />}
        </button>
      )}
    </div>
  )
}

export function VoiceStatus({ voice }: { voice: ReturnType<typeof useVoice> }) {
  if (voice.mode !== 'handsFree' && !voice.listening && !voice.speaking) return null

  const label = voice.speaking
    ? 'Tutor speaking'
    : voice.listening
      ? voice.interim || 'Listening…'
      : 'Hands-free is on'

  return (
    <div className="flex shrink-0 items-center justify-between gap-3 border-b border-border bg-accent-soft/25 px-4 py-2 sm:px-6">
      <p className="flex min-w-0 items-center gap-2 text-[12px] text-text-muted">
        <span
          className={cn(
            'size-1.5 shrink-0 rounded-full',
            voice.speaking ? 'bg-accent' : 'animate-pulse bg-danger',
          )}
        />
        <span className="truncate">{label}</span>
        {!voice.usingAzure && voice.speaking && (
          <span className="shrink-0 text-text-subtle">· browser voice</span>
        )}
      </p>

      {(voice.speaking || voice.mode === 'handsFree') && (
        <button
          type="button"
          onClick={() => {
            voice.stopSpeaking()
            voice.toggleMode('off')
          }}
          className="flex shrink-0 items-center gap-1 text-[12px] text-text-muted transition-colors hover:text-danger"
        >
          <Square className="size-3" />
          Stop
        </button>
      )}
    </div>
  )
}
