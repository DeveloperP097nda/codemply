import { api } from '@/lib/api'

let audio: HTMLAudioElement | null = null
let objectUrl: string | null = null

export function stopSpeaking() {
  if (audio) {
    audio.pause()
    audio.src = ''
    audio = null
  }

  if (objectUrl) {
    URL.revokeObjectURL(objectUrl)
    objectUrl = null
  }

  window.speechSynthesis?.cancel()
}

function speakInBrowser(text: string) {
  return new Promise<void>((resolve) => {
    if (!window.speechSynthesis) {
      resolve()

      return
    }

    const utterance = new SpeechSynthesisUtterance(text)

    utterance.rate = 0.98
    utterance.onend = () => resolve()
    utterance.onerror = () => resolve()

    window.speechSynthesis.speak(utterance)
  })
}

function playBlob(blob: Blob) {
  return new Promise<void>((resolve, reject) => {
    stopSpeaking()

    objectUrl = URL.createObjectURL(blob)
    audio = new Audio(objectUrl)

    audio.onended = () => resolve()
    audio.onerror = () => reject(new Error('Could not play the audio.'))

    void audio.play().catch(reject)
  })
}

export async function speak(text: string, useAzure: boolean) {
  stopSpeaking()

  if (!text.trim()) return

  if (useAzure) {
    try {
      await playBlob(await api.synthesize(text))

      return
    } catch {
      await speakInBrowser(text)

      return
    }
  }

  await speakInBrowser(text)
}

export async function narrate(written: string, useAzure: boolean) {
  let script = written

  try {
    script = (await api.narrate(written)).script || written
  } catch {
    script = written
  }

  await speak(script, useAzure)

  return script
}
