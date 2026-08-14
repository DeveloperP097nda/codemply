const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? ''

const TOKEN_KEY = 'codemply.token'

export function getToken() {
  return localStorage.getItem(TOKEN_KEY)
}

export function setToken(token: string | null) {
  if (token) localStorage.setItem(TOKEN_KEY, token)
  else localStorage.removeItem(TOKEN_KEY)
}

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors?: Record<string, string[]>

  constructor(status: number, message: string, fieldErrors?: Record<string, string[]>) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = fieldErrors
  }

  get isUnauthenticated() {
    return this.status === 401
  }
}

type ProblemDetails = {
  title?: string
  errors?: Record<string, string[]>
  error?: string
}

async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
  const token = getToken()

  const response = await fetch(`${BASE_URL}${path}`, {
    ...init,
    headers: {
      ...(init.body ? { 'Content-Type': 'application/json' } : {}),
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
      ...init.headers,
    },
  })

  if (response.status === 204) return undefined as T

  const isJson = response.headers.get('content-type')?.includes('application/json')
  const payload = isJson ? await response.json().catch(() => null) : null

  if (!response.ok) {
    const problem = payload as ProblemDetails | null

    const message =
      problem?.error ??
      (problem?.errors ? Object.values(problem.errors).flat()[0] : undefined) ??
      problem?.title ??
      `Request failed (${response.status})`

    throw new ApiError(response.status, message, problem?.errors)
  }

  return payload as T
}

export type AuthResponse = {
  accessToken: string
  expiresAt: string
  userId: string
  email: string
}

export type CurrentUser = {
  userId: string
  email: string
  subscriptionTier: string
  createdAt: string
  hasApiKey: boolean
}

export type ApiKeyRecord = {
  id: string
  provider: string
  label: string
  hint: string
  model: string | null
  isActive: boolean
  createdAt: string
}

export type LlmProvider = 'Anthropic' | 'OpenAI' | 'Gemini' | 'Groq'

export type LlmProviderOption = {
  provider: LlmProvider
  displayName: string
  defaultModel: string
  consoleUrl: string
  hasFreeTier: boolean
  note: string
}

export type RoadmapSummary = {
  id: string
  topic: string
  sourceType: string
  status: string
  generatedAt: string
  topicCount: number
  completedTopicCount: number
}

export type RoadmapTopic = {
  id: string
  title: string
  summary: string
  orderIndex: number
  status: 'NotStarted' | 'InProgress' | 'Completed'
  completedAt: string | null
  isChallengeTopic: boolean
  hasCheatsheet: boolean
}

export type ChallengeLevel = 'Intermediate' | 'Moderate' | 'Hard'

export type Roadmap = {
  id: string
  topic: string
  sourceType: string
  status: string
  generatedAt: string
  topics: RoadmapTopic[]
}

export type LearnerStage = 'Beginner' | 'Some' | 'Experienced'

export type TeachingStyle = 'Balanced' | 'MoreTheory' | 'MoreCode'

export type ProjectMode = 'None' | 'Existing' | 'Scaffold' | 'FromScratch'

export type BuildIdea = { title: string; description: string; teaches: string }

export type RoadmapBrief = {
  topic: string
  context?: string
  sourceType?: 'Manual' | 'Resume'
  stage: LearnerStage
  style: TeachingStyle
  buildGoal?: string
  projectMode: ProjectMode
  projectPath?: string
}

export type SkillGap = { skill: string; rationale: string; priority: string }

export type GapAnalysis = {
  strengths: string[]
  gaps: SkillGap[]
  suggestedRoadmapTopics: string[]
}

export type TutorTurn = { role: 'tutor' | 'learner'; text: string }

export type LearningTaskStatus = 'NotStarted' | 'InProgress' | 'AwaitingReview' | 'Completed'

export type LearningTask = {
  id: string
  description: string
  orderIndex: number
  verificationType: 'CodeCheck' | 'Quiz' | 'Both'
  status: LearningTaskStatus
  tutorFeedback: string | null
  isChallenge: boolean
  level: string | null
}

export type TopicDetail = {
  id: string
  roadmapId: string
  roadmapTopic: string
  title: string
  summary: string
  position: number
  topicCount: number
  status: 'NotStarted' | 'InProgress' | 'Completed'
  cheatsheet: string | null
  projectPath: string | null
  nextTopicId: string | null
}

export type Transcript = { topicStatus: string; messages: TutorTurn[] }

export type QuizQuestion = {
  id: string
  question: string
  answer: string | null
  isCorrect: boolean | null
  feedback: string | null
}

export type AnswerResult = {
  question: QuizQuestion
  taskStatus: LearningTaskStatus
  allAnswered: boolean
}

export type ActivityDay = { date: string; events: number }

export type RecentTopic = {
  topicId: string
  roadmapId: string
  roadmapTopic: string
  title: string
  status: string
  at: string
}

export type ProgressSummary = {
  roadmapCount: number
  topicCount: number
  topicsCompleted: number
  taskCount: number
  tasksCompleted: number
  questionsAnswered: number
  questionsCorrect: number
  codeReviews: number
  currentStreak: number
  longestStreak: number
  activity: ActivityDay[]
  recent: RecentTopic[]
}

export type ProjectState = {
  roadmapId: string
  projectPath: string | null
  projectMode: ProjectMode
  projectSummary: string | null
  summarisedAt: string | null
  companionOnline: boolean
}

export type CompanionDevice = {
  id: string
  name: string
  watchedPath: string | null
  pairedAt: string
  lastSeenAt: string | null
  online: boolean
}

export type CodeReview = {
  verdict: 'Pass' | 'Revise'
  feedback: string
  verificationQuestion: string | null
  taskStatus: LearningTaskStatus
}

export type LocalRuntime = 'Ollama' | 'LmStudio' | 'Bionic' | 'Custom'

export type LocalRuntimeOption = {
  runtime: LocalRuntime
  displayName: string
  defaultBaseUrl: string
  hint: string
}

export type LocalLlmSettings = {
  useLocalLlm: boolean
  runtime: LocalRuntime | null
  baseUrl: string | null
  model: string | null
}

export type SpeechKeyStatus = {
  hasSpeechKey: boolean
  hint: string | null
  region: string | null
  voice: string | null
}

export type SpeechVoice = {
  name: string
  displayName: string
  locale: string
  gender: string
}

async function requestBlob(path: string, body: unknown): Promise<Blob> {
  const token = getToken()

  const response = await fetch(`${BASE_URL}${path}`, {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: JSON.stringify(body),
  })

  if (!response.ok) {
    const payload = (await response.json().catch(() => null)) as ProblemDetails | null

    throw new ApiError(response.status, payload?.error ?? 'Could not synthesize speech.')
  }

  return response.blob()
}

export const api = {
  register: (email: string, password: string) =>
    request<AuthResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  login: (email: string, password: string) =>
    request<AuthResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  me: () => request<CurrentUser>('/api/auth/me'),

  changePassword: (currentPassword: string, newPassword: string) =>
    request<void>('/api/auth/change-password', {
      method: 'POST',
      body: JSON.stringify({ currentPassword, newPassword }),
    }),

  listApiKeys: () => request<ApiKeyRecord[]>('/api/me/api-keys'),

  addApiKey: (provider: LlmProvider, apiKey: string, label?: string, model?: string) =>
    request<ApiKeyRecord>('/api/me/api-keys', {
      method: 'POST',
      body: JSON.stringify({
        provider,
        apiKey,
        label: label?.trim() || undefined,
        model: model?.trim() || undefined,
      }),
    }),

  editApiKey: (
    keyId: string,
    changes: { label?: string; apiKey?: string; model?: string },
  ) =>
    request<ApiKeyRecord>(`/api/me/api-keys/${keyId}`, {
      method: 'PUT',
      body: JSON.stringify({
        label: changes.label?.trim() || undefined,
        apiKey: changes.apiKey?.trim() || undefined,
        model: changes.model?.trim() || undefined,
      }),
    }),

  activateApiKey: (keyId: string) =>
    request<ApiKeyRecord>(`/api/me/api-keys/${keyId}/activate`, { method: 'PUT' }),

  deleteApiKey: (keyId: string) =>
    request<void>(`/api/me/api-keys/${keyId}`, { method: 'DELETE' }),

  listProviders: () => request<LlmProviderOption[]>('/api/llm-providers'),

  listModels: (provider: LlmProvider, apiKey?: string) =>
    request<string[]>('/api/me/models', {
      method: 'POST',
      body: JSON.stringify({ provider, apiKey: apiKey?.trim() || undefined }),
    }),

  analyzeGaps: (resumeText: string) =>
    request<GapAnalysis>('/api/gap-analysis', {
      method: 'POST',
      body: JSON.stringify({ resumeText }),
    }),

  listRoadmaps: () => request<RoadmapSummary[]>('/api/roadmaps'),

  getRoadmap: (id: string) => request<Roadmap>(`/api/roadmaps/${id}`),

  deleteRoadmap: (id: string) => request<void>(`/api/roadmaps/${id}`, { method: 'DELETE' }),

  createChallenge: (roadmapId: string, level: ChallengeLevel) =>
    request<{ topicId: string; taskId: string; description: string; level: string }>(
      `/api/roadmaps/${roadmapId}/challenges`,
      { method: 'POST', body: JSON.stringify({ level }) },
    ),

  createRoadmap: (brief: RoadmapBrief) =>
    request<Roadmap>('/api/roadmaps', {
      method: 'POST',
      body: JSON.stringify({ sourceType: 'Manual', ...brief }),
    }),

  buildIdeas: (topic: string, stage: LearnerStage) =>
    request<BuildIdea[]>('/api/roadmaps/build-ideas', {
      method: 'POST',
      body: JSON.stringify({ topic, stage }),
    }),

  getTranscript: (topicId: string) => request<Transcript>(`/api/topics/${topicId}/messages`),

  sendMessage: (topicId: string, message: string) =>
    request<{ reply: string; topicStatus: string }>(`/api/topics/${topicId}/messages`, {
      method: 'POST',
      body: JSON.stringify({ message }),
    }),

  completeTopic: (topicId: string) =>
    request<{ topicStatus: string }>(`/api/topics/${topicId}/complete`, { method: 'POST' }),

  reopenTopic: (topicId: string) =>
    request<{ topicStatus: string }>(`/api/topics/${topicId}/reopen`, { method: 'POST' }),

  getProjectState: (roadmapId: string) =>
    request<ProjectState>(`/api/roadmaps/${roadmapId}/project`),

  setProjectPath: (roadmapId: string, path: string) =>
    request<ProjectState>(`/api/roadmaps/${roadmapId}/project/path`, {
      method: 'PUT',
      body: JSON.stringify({ path }),
    }),

  scanProject: (roadmapId: string) =>
    request<ProjectState>(`/api/roadmaps/${roadmapId}/project/scan`, { method: 'POST' }),

  scaffoldProject: (roadmapId: string) =>
    request<{ summary: string; runCommand: string; files: string[] }>(
      `/api/roadmaps/${roadmapId}/project/scaffold`,
      { method: 'POST' },
    ),

  getProgress: () => request<ProgressSummary>('/api/progress'),

  getQuiz: (taskId: string) => request<QuizQuestion[]>(`/api/tasks/${taskId}/quiz`),

  generateQuiz: (taskId: string) =>
    request<QuizQuestion[]>(`/api/tasks/${taskId}/quiz`, { method: 'POST' }),

  answerQuiz: (quizId: string, answer: string) =>
    request<AnswerResult>(`/api/quiz/${quizId}/answer`, {
      method: 'POST',
      body: JSON.stringify({ answer }),
    }),

  createPairingCode: () =>
    request<{ code: string; expiresAt: string }>('/api/companion/pair-code', { method: 'POST' }),

  listDevices: () => request<CompanionDevice[]>('/api/companion/devices'),

  unpairDevice: (deviceId: string) =>
    request<void>(`/api/companion/devices/${deviceId}`, { method: 'DELETE' }),

  reviewTask: (taskId: string) =>
    request<CodeReview>(`/api/tasks/${taskId}/review`, {
      method: 'POST',
      body: JSON.stringify({}),
    }),

  listLocalRuntimes: () => request<LocalRuntimeOption[]>('/api/local-runtimes'),

  getLocalLlm: () => request<LocalLlmSettings>('/api/me/local-llm'),

  probeLocalLlm: (runtime: LocalRuntime, baseUrl: string) =>
    request<string[]>('/api/me/local-llm/probe', {
      method: 'POST',
      body: JSON.stringify({ runtime, baseUrl }),
    }),

  saveLocalLlm: (runtime: LocalRuntime, baseUrl: string, model: string) =>
    request<LocalLlmSettings>('/api/me/local-llm', {
      method: 'PUT',
      body: JSON.stringify({ runtime, baseUrl, model }),
    }),

  setLocalLlmMode: (useLocalLlm: boolean) =>
    request<LocalLlmSettings>('/api/me/local-llm/mode', {
      method: 'PUT',
      body: JSON.stringify({ useLocalLlm }),
    }),

  deleteLocalLlm: () => request<void>('/api/me/local-llm', { method: 'DELETE' }),

  getSpeechKey: () => request<SpeechKeyStatus>('/api/me/speech-key'),

  setSpeechKey: (apiKey: string, region: string, voice?: string) =>
    request<SpeechKeyStatus>('/api/me/speech-key', {
      method: 'PUT',
      body: JSON.stringify({ apiKey, region, voice: voice?.trim() || undefined }),
    }),

  setSpeechVoice: (voice: string) =>
    request<SpeechKeyStatus>('/api/me/speech-key/voice', {
      method: 'PUT',
      body: JSON.stringify({ voice }),
    }),

  deleteSpeechKey: () => request<void>('/api/me/speech-key', { method: 'DELETE' }),

  listVoices: () => request<SpeechVoice[]>('/api/speech/voices'),

  narrate: (text: string) =>
    request<{ script: string }>('/api/speech/narrate', {
      method: 'POST',
      body: JSON.stringify({ text }),
    }),

  synthesize: (text: string) => requestBlob('/api/speech/synthesize', { text }),

  getTopic: (topicId: string) => request<TopicDetail>(`/api/topics/${topicId}`),

  getTasks: (topicId: string) => request<LearningTask[]>(`/api/topics/${topicId}/tasks`),

  generateTasks: (topicId: string) =>
    request<LearningTask[]>(`/api/topics/${topicId}/tasks`, { method: 'POST' }),

  setTaskStatus: (taskId: string, status: LearningTaskStatus) =>
    request<LearningTask[]>(`/api/tasks/${taskId}/status`, {
      method: 'PUT',
      body: JSON.stringify({ status }),
    }),
}
