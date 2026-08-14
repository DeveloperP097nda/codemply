import { HubConnectionBuilder, HubConnectionState, LogLevel, type HubConnection } from '@microsoft/signalr'
import { getToken } from '@/lib/api'

export type TutorStreamEvent = {
  text?: string
  topicStatus?: string
  error?: string
}

const HUB_URL = `${import.meta.env.VITE_API_BASE_URL ?? ''}/hubs/tutor`

let connection: HubConnection | null = null
let starting: Promise<HubConnection> | null = null

function create() {
  return new HubConnectionBuilder()
    .withUrl(HUB_URL, { accessTokenFactory: () => getToken() ?? '' })
    .withAutomaticReconnect()
    .configureLogging(LogLevel.Warning)
    .build()
}

export async function getConnection(): Promise<HubConnection> {
  if (connection?.state === HubConnectionState.Connected) return connection

  if (!starting) {
    connection = connection ?? create()

    starting = connection
      .start()
      .then(() => connection!)
      .finally(() => {
        starting = null
      })
  }

  return starting
}

export function resetConnection() {
  const current = connection

  connection = null
  starting = null

  return current?.stop()
}

export function streamReply(
  topicId: string,
  message: string,
  handlers: {
    onChunk: (text: string) => void
    onDone: (topicStatus?: string) => void
    onError: (message: string) => void
  },
) {
  let cancelled = false
  let subscription: { dispose: () => void } | undefined

  const run = async () => {
    let hub: HubConnection

    try {
      hub = await getConnection()
    } catch {
      if (!cancelled) handlers.onError('Lost the connection to the tutor. Please retry.')

      return
    }

    if (cancelled) return

    let status: string | undefined

    subscription = hub.stream<TutorStreamEvent>('StreamReply', topicId, message).subscribe({
      next: (event) => {
        if (cancelled) return

        if (event.error) {
          handlers.onError(event.error)

          return
        }

        if (event.text) handlers.onChunk(event.text)
        if (event.topicStatus) status = event.topicStatus
      },
      complete: () => {
        if (!cancelled) handlers.onDone(status)
      },
      error: (error) => {
        if (cancelled) return

        handlers.onError(
          error instanceof Error && error.message
            ? error.message
            : 'The tutor stopped responding. Please retry.',
        )
      },
    })
  }

  void run()

  return () => {
    cancelled = true
    subscription?.dispose()
  }
}
