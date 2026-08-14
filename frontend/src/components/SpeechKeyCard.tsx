import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { AudioLines, ExternalLink, ShieldCheck, Trash2 } from 'lucide-react'
import { api, ApiError } from '@/lib/api'
import { Button } from '@/components/ui/Button'
import { Input, Select } from '@/components/ui/Input'
import { Card } from '@/components/ui/primitives'
import { useToast } from '@/components/ui/Toast'

const regions = [
  'eastus',
  'eastus2',
  'westus2',
  'westeurope',
  'northeurope',
  'centralindia',
  'southeastasia',
  'uksouth',
  'australiaeast',
]

export function SpeechKeyCard() {
  const queryClient = useQueryClient()
  const toast = useToast()

  const [apiKey, setApiKey] = useState('')
  const [region, setRegion] = useState('eastus')

  const { data: status } = useQuery({
    queryKey: ['speech-key'],
    queryFn: api.getSpeechKey,
  })

  const { data: voices } = useQuery({
    queryKey: ['speech-voices'],
    queryFn: api.listVoices,
    enabled: Boolean(status?.hasSpeechKey),
    retry: false,
    staleTime: 30 * 60 * 1000,
  })

  const english = voices?.filter((option) => option.locale.startsWith('en-')) ?? []

  const save = useMutation({
    mutationFn: () => api.setSpeechKey(apiKey.trim(), region),
    onSuccess: async () => {
      setApiKey('')
      await queryClient.invalidateQueries({ queryKey: ['speech-key'] })
      await queryClient.invalidateQueries({ queryKey: ['speech-voices'] })
      toast({ tone: 'success', title: 'Voice connected' })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not save that key',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const changeVoice = useMutation({
    mutationFn: api.setSpeechVoice,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['speech-key'] })
    },
    onError: (error) =>
      toast({
        tone: 'error',
        title: 'Could not change the voice',
        description: error instanceof ApiError ? error.message : undefined,
      }),
  })

  const remove = useMutation({
    mutationFn: api.deleteSpeechKey,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['speech-key'] })
      toast({
        tone: 'info',
        title: 'Voice key removed',
        description: 'Voice falls back to your browser.',
      })
    },
  })

  return (
    <Card className="p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 className="text-[15px] font-medium">Tutor voice</h2>
          <p className="mt-1 text-[13px] text-text-muted text-pretty">
            Optional. Without a key the tutor still speaks, using your browser's built-in voice.
            An Azure Speech key gets you a natural one — the free tier covers about 8 hours a month.
          </p>
        </div>
        <AudioLines className="size-4 shrink-0 text-text-subtle" />
      </div>

      {status?.hasSpeechKey ? (
        <div className="mt-5 space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border bg-bg px-3.5 py-3">
            <div className="flex items-center gap-2.5">
              <ShieldCheck className="size-4 text-success" />
              <div>
                <p className="font-mono text-[13px]">{status.hint}</p>
                <p className="text-[12px] text-text-subtle">{status.region}</p>
              </div>
            </div>
            <Button
              variant="ghost"
              size="sm"
              loading={remove.isPending}
              onClick={() => remove.mutate()}
              className="text-danger hover:bg-danger-soft hover:text-danger"
            >
              <Trash2 className="size-3.5" />
              Remove
            </Button>
          </div>

          {english.length > 0 && (
            <Select
              label="Voice"
              value={status.voice ?? ''}
              onChange={(event) => changeVoice.mutate(event.target.value)}
              hint="Multilingual voices sound the most natural."
            >
              {english.map((option) => (
                <option key={option.name} value={option.name}>
                  {option.displayName} · {option.locale} · {option.gender}
                </option>
              ))}
            </Select>
          )}
        </div>
      ) : (
        <form
          className="mt-5 space-y-4"
          onSubmit={(event) => {
            event.preventDefault()
            save.mutate()
          }}
        >
          <Input
            label="Azure Speech key"
            type="password"
            autoComplete="off"
            spellCheck={false}
            placeholder="Paste your key"
            minLength={20}
            className="font-mono text-[13px]"
            value={apiKey}
            onChange={(event) => setApiKey(event.target.value)}
          />

          <Select
            label="Region"
            value={region}
            onChange={(event) => setRegion(event.target.value)}
            hint="Must match the region your Speech resource was created in."
          >
            {regions.map((option) => (
              <option key={option} value={option}>
                {option}
              </option>
            ))}
          </Select>

          <a
            href="https://portal.azure.com/#create/Microsoft.CognitiveServicesSpeechServices"
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-1.5 text-[12px] text-text-muted underline-offset-4 hover:text-accent hover:underline"
          >
            Create a free Speech resource
            <ExternalLink className="size-3" />
          </a>

          <Button
            type="submit"
            loading={save.isPending}
            disabled={apiKey.trim().length < 20}
            className="w-full"
          >
            Connect voice
          </Button>
        </form>
      )}
    </Card>
  )
}
