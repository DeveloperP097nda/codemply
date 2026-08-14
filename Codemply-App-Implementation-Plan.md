# Codemply — Complete Application Implementation Plan

## 1. Vision

**Codemply** is a hands-on, voice-and-text enabled AI tutor for developers. Unlike Udemy/Coursera (passive video) or plain AI chatbots (Q&A only), this app:

- Analyzes a learner's resume/LinkedIn to find skill gaps against current market trends
- Generates a personalized learning roadmap
- Teaches topic-by-topic through **real coding tasks in the learner's actual project folder**
- Verifies understanding via code inspection + spot quizzes (not just "mark as complete")
- Talks to the learner in real time via voice or text, like a live human tutor

Launch strategy: **Bring Your Own Key (BYOK)** — learner supplies their own Claude/OpenAI API key. This removes AI cost risk during validation. Once traction is proven, move to a hosted model with your own managed AI backend and subscription pricing.

---

**Naming note:** "Codemply" checked clear against web/trademark/company searches during planning. Before finalizing, confirm domain availability (.com/.dev) and check USPTO TESS (or your local trademark registry) directly, since no search can guarantee full global uniqueness.

## 2. High-Level Architecture

```
┌─────────────────────┐
│   Web App (Next.js  │  <-- learner-facing UI, voice + text chat,
│   or React + .NET)  │      roadmap view, progress dashboard
└──────────┬───────────┘
           │ HTTPS / SignalR (WebSocket)
┌──────────▼───────────┐
│  ASP.NET Core Backend│  <-- roadmap engine, tutor orchestration,
│  (Web API + SignalR) │      memory/summary management, auth
└──────┬─────────┬─────┘
       │         │
┌──────▼───┐ ┌───▼────────┐
│ SQL Server│ │  MongoDB   │
│ (structured)│ (unstructured)
│ users,     │ transcripts,
│ roadmaps,  │ code snippets,
│ progress   │ AI feedback logs
└────────────┘ └────────────┘
           │
┌──────────▼────────────────┐
│  Local Companion Agent    │  <-- small .NET app on learner's
│  (.NET, FileSystemWatcher)│      machine, watches project folder,
│  Runs on localhost, talks │      reports code changes via SignalR
│  to backend via SignalR   │
└────────────────────────────┘
           │
┌──────────▼────────────────┐
│  LLM Provider (BYOK)      │  <-- Claude / OpenAI, called using
│  Claude Sonnet / GPT-4.x  │      learner's own API key
└────────────────────────────┘
```

---

## 3. Tech Stack (Latest Stable, .NET-Centric)

| Layer | Choice | Why |
|---|---|---|
| Frontend | **Next.js 15 (React 19)** or **Blazor (.NET 9)** | Next.js if you want the widest hiring/community pool and best voice/web-audio ecosystem support; Blazor if you want single-language full-stack (.NET everywhere). Recommendation: Next.js for frontend, .NET for backend — best of both worlds. |
| Backend API | **ASP.NET Core 9 Web API** | You already know .NET; modern, fast, first-class async support |
| Real-time | **SignalR** | Native .NET real-time layer for chat, voice streaming events, and companion agent communication |
| Structured DB | **SQL Server 2022** (or Azure SQL) | Users, auth, roadmaps, topic progress, subscriptions |
| Unstructured DB | **MongoDB 8** (Atlas or self-hosted) | Conversation transcripts, code snippets, AI feedback, session summaries |
| ORM | **Entity Framework Core 9** (SQL) + **MongoDB.Driver** (Mongo) | Standard, well-supported |
| Local Companion | **.NET 9 console/tray app** using `FileSystemWatcher` | Reuses your .NET skills, lightweight, cross-platform via .NET |
| Auth | **ASP.NET Core Identity + JWT**, optionally Clerk/Auth0 later | Fast to implement, secure |
| Voice STT | **Deepgram** or **OpenAI Whisper API** | High accuracy, low latency streaming |
| Voice TTS | **ElevenLabs** (best quality) or **Azure Speech** (cheaper, good .NET SDK) | Natural voice output |
| LLM | **BYOK** — Claude (Anthropic API) or OpenAI, user-supplied key | No AI cost to you at launch |
| Hosting | **Azure App Service** (backend) + **Vercel** (Next.js frontend) or all-Azure | Azure pairs naturally with .NET stack |
| Containerization | **Docker** + optionally **Azure Container Apps** later | Clean deployment, easy scaling later |

---

## 4. Database Design

### 4.1 SQL Server (Structured)

**Users**
- Id, Email, PasswordHash, CreatedAt, SubscriptionTier, EncryptedApiKey

**Roadmaps**
- Id, UserId, Topic (e.g. "React"), GeneratedAt, SourceType (resume/manual), Status

**RoadmapTopics**
- Id, RoadmapId, Title, OrderIndex, Status (NotStarted/InProgress/Completed), CompletedAt

**Tasks**
- Id, RoadmapTopicId, Description, VerificationType (CodeCheck/Quiz/Both), Status

**QuizResults**
- Id, TaskId, Question, LearnerAnswer, IsCorrect, Timestamp

### 4.2 MongoDB (Unstructured)

**conversations** collection
```json
{
  "_id": "...",
  "userId": "...",
  "roadmapTopicId": "...",
  "messages": [
    { "role": "tutor", "text": "...", "timestamp": "..." },
    { "role": "learner", "text": "...", "timestamp": "..." }
  ],
  "sessionSummary": "Learner completed component basics, struggled with props typing"
}
```

**code_snapshots** collection
```json
{
  "_id": "...",
  "userId": "...",
  "taskId": "...",
  "filePath": "src/components/Button.jsx",
  "diff": "...",
  "aiReview": "Correct implementation, minor prop-typing issue",
  "timestamp": "..."
}
```

**learner_memory** collection (the token-optimization layer)
```json
{
  "_id": "...",
  "userId": "...",
  "roadmapId": "...",
  "rollingSummary": "Learner is on React, completed Components & Props, currently on State Management. Tends to skip TypeScript typing.",
  "lastUpdated": "..."
}
```

> **Token optimization strategy:** Never send full conversation history to the LLM. Each tutor call sends: (1) the `rollingSummary`, (2) the last 2–4 message turns, (3) the current task context only. The summary is regenerated periodically (e.g., every 10 messages or topic completion) via a cheap summarization call.

---

## 5. Core User Flow

1. **Onboarding** — learner signs up, pastes API key (encrypted at rest), uploads resume/LinkedIn or states a goal directly.
2. **Gap Analysis** — backend sends resume text + "current tech trends" context to LLM, gets back a skill-gap report.
3. **Roadmap Generation** — learner picks a target skill; LLM generates ordered topic list, stored in `Roadmaps` + `RoadmapTopics`.
4. **Environment Setup** — tutor walks learner through installing tools, creating project folder; learner installs the **Local Companion Agent** and points it at that folder.
5. **Topic Teaching Loop** (repeats per topic):
   - Tutor explains concept (text/voice) with code examples
   - Tutor assigns a task ("implement a functional component with props")
   - Learner codes in their own editor; companion agent detects file changes
   - Learner says "I'm done" (voice or text)
   - Backend pulls the relevant diff from the companion agent, sends to LLM for review
   - LLM gives feedback; may ask a verification question to confirm real understanding (not copy-paste)
   - On pass, topic marked complete, `rollingSummary` updated, move to next topic
6. **Progress Dashboard** — learner sees roadmap completion, revisit past topics, view session history.

---

## 6. Local Companion Agent — Design Notes

- Built in .NET 9, runs as a small background/tray app
- On launch, connects to backend via SignalR using the learner's session token
- Learner selects a folder to watch; agent uses `FileSystemWatcher` to detect saves
- On "I'm done," agent computes a diff against the last snapshot and sends only the changed content (not the whole project) — this keeps payloads small and protects learner privacy
- No code ever leaves the machine except the specific diff being reviewed, and only when the learner explicitly signals completion

---

## 7. Security & Privacy Considerations

- API keys encrypted at rest (e.g., ASP.NET Data Protection API or Azure Key Vault), never logged
- Local companion only transmits explicit diffs, never full filesystem access to backend
- All traffic over HTTPS/WSS
- Clear consent screen explaining exactly what the companion agent can see and send
- Rate-limit and sandbox any code execution if you later add "run this code" verification (don't execute arbitrary learner code on your servers without sandboxing — e.g., Docker-in-Docker or a service like Judge0)

---

## 8. Build Phases & Rough Timeline

| Phase | Scope | Est. Time (solo/small team) |
|---|---|---|
| **Phase 1** | Web app, auth, BYOK key storage, resume gap analysis, roadmap generation, text-based tutor chat | 4–6 weeks |
| **Phase 2** | Voice layer (STT/TTS integration), SignalR real-time chat | 2–3 weeks |
| **Phase 3** | Local Companion Agent, file watching, diff-based code review loop | 3–4 weeks |
| **Phase 4** | Verification quizzes, rolling memory summarization, progress dashboard | 2–3 weeks |
| **Phase 5** | Polish, onboarding UX, beta launch with BYOK | 2 weeks |
| **Phase 6** (post-validation) | Own hosted AI backend, subscription billing, usage-based cost optimization (cheap model for routine checks, strong model for teaching moments) | Ongoing |

---

## 9. Open Decisions to Revisit

- Next.js vs Blazor for frontend (recommendation: Next.js, for voice/web ecosystem maturity)
- Deepgram vs Whisper for STT; ElevenLabs vs Azure Speech for TTS (cost vs quality tradeoff)
- Self-hosted MongoDB vs Atlas (ops overhead vs cost)
- Code execution sandboxing approach, if/when you add "run my code" verification beyond static review

---

## 10. Differentiation Summary (why this beats existing tools)

| Feature | Udemy/Coursera | ChatGPT/Claude directly | Cursor/Windsurf | **This App** |
|---|---|---|---|---|
| Personalized roadmap from resume | ❌ | Partial (manual prompting) | ❌ | ✅ |
| Real project-based tasks | ❌ | ❌ | ✅ (but no curriculum) | ✅ |
| Live voice tutoring | ❌ | Partial | ❌ | ✅ |
| Verifies real understanding | ❌ | ❌ | ❌ | ✅ |
| Structured, adaptive curriculum | ✅ (static) | ❌ | ❌ | ✅ (adaptive) |
