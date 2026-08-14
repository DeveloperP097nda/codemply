type RecognitionEventLike = {
  resultIndex: number
  results: ArrayLike<ArrayLike<{ transcript: string }> & { isFinal: boolean }>
}

type RecognitionLike = {
  lang: string
  continuous: boolean
  interimResults: boolean
  start: () => void
  stop: () => void
  abort: () => void
  onresult: ((event: RecognitionEventLike) => void) | null
  onerror: ((event: { error: string }) => void) | null
  onend: (() => void) | null
}

type RecognitionConstructor = new () => RecognitionLike

function constructor(): RecognitionConstructor | undefined {
  const scope = window as unknown as {
    SpeechRecognition?: RecognitionConstructor
    webkitSpeechRecognition?: RecognitionConstructor
  }

  return scope.SpeechRecognition ?? scope.webkitSpeechRecognition
}

export const dictationSupported = () => constructor() !== undefined

export type DictationHandlers = {
  onInterim: (text: string) => void
  onFinal: (text: string) => void
  onError: (message: string, fatal: boolean) => void
  onEnd: () => void
}

const fatalErrors = ['not-allowed', 'service-not-allowed', 'language-not-supported']

export function startDictation(handlers: DictationHandlers, continuous: boolean) {
  const Recognition = constructor()

  if (!Recognition) {
    handlers.onError('This browser cannot listen. Try Chrome or Edge.', true)
    handlers.onEnd()

    return () => {}
  }

  const recognition = new Recognition()

  recognition.lang = navigator.language || 'en-US'
  recognition.continuous = continuous
  recognition.interimResults = true

  let stopped = false

  recognition.onresult = (event) => {
    let interim = ''

    for (let index = event.resultIndex; index < event.results.length; index += 1) {
      const result = event.results[index]
      const text = result[0]?.transcript ?? ''

      if (result.isFinal) handlers.onFinal(text.trim())
      else interim += text
    }

    if (interim) handlers.onInterim(interim.trim())
  }

  recognition.onerror = (event) => {
    if (stopped || event.error === 'aborted' || event.error === 'no-speech') return

    const fatal = fatalErrors.includes(event.error)

    handlers.onError(
      fatal
        ? 'Microphone access was blocked. Allow it in your browser settings.'
        : 'The microphone dropped out. Retrying.',
      fatal,
    )
  }

  recognition.onend = () => {
    if (!stopped) handlers.onEnd()
  }

  try {
    recognition.start()
  } catch {
    handlers.onError('Could not start the microphone.', true)
    handlers.onEnd()
  }

  return () => {
    stopped = true
    recognition.abort()
  }
}
