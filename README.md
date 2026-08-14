# Codemply

Hands-on, voice-and-text AI tutor for developers. See [Codemply-App-Implementation-Plan.md](Codemply-App-Implementation-Plan.md) for the full product and architecture plan.

## Repo layout

```
frontend/           React 19 + TypeScript + Vite — learner-facing web UI
backend/
  Codemply.Api/      ASP.NET Core 10 Web API — roadmap engine, tutor orchestration, auth
companion-agent/
  Codemply.CompanionAgent/  .NET 10 console app — watches the learner's project folder
Codemply.sln         Solution file (backend + companion agent)
```

## Prerequisites

- Node.js 24+
- .NET 10 SDK
- SQL Server (local instance) — used for users, roadmaps, progress
- MongoDB (local instance) — used for transcripts, code snapshots, rolling memory

## Getting started

### Frontend

```
cd frontend
npm install
npm run dev          # http://localhost:5173
```

React 19 + Vite + Tailwind v4, with React Router for routing, TanStack Query for server
state, and Motion for transitions. The dev server proxies `/api` to `http://localhost:5293`,
so the browser stays same-origin — set `VITE_API_TARGET` to point at a different backend, or
`VITE_API_BASE_URL` at build time to call an absolute URL in production.

Theming uses semantic CSS custom properties (`--bg`, `--surface`, `--accent`, …) whose values
swap between `:root` and `.dark`, mapped into Tailwind via `@theme inline`. Components read
the semantic name, so almost nothing needs a `dark:` variant. The theme is applied by an
inline script in `index.html` before first paint to avoid a flash of the wrong theme.

### Backend API

```
cd backend/Codemply.Api
dotnet user-secrets set "Jwt:Key" "<your-own-local-signing-key>"
dotnet run
```

`dotnet run` opens Swagger UI in the browser automatically. It is served at `/swagger` in
Development (the raw document is at `/openapi/v1.json`); the default profile listens on
`https://localhost:7226` and `http://localhost:5293`. Endpoints that need a token show a padlock —
call `POST /api/auth/register` or `/api/auth/login`, then paste the returned `accessToken` into the
**Authorize** dialog.

### Endpoints so far

| Method | Route | Auth | Purpose |
|---|---|---|---|
| GET | `/api/health` | — | SQL Server + MongoDB connectivity |
| POST | `/api/auth/register` | — | Create a learner account, returns a JWT |
| POST | `/api/auth/login` | — | Exchange credentials for a JWT |
| GET | `/api/auth/me` | Bearer | Current learner's profile |
| PUT | `/api/me/api-key` | Bearer | Store/replace the learner's BYOK provider key |
| GET | `/api/me/api-key` | Bearer | Whether a key is stored, plus a masked hint |
| DELETE | `/api/me/api-key` | Bearer | Remove the stored key |
| POST | `/api/gap-analysis` | Bearer | *(optional)* Resume text → skill gaps + suggested skills |
| POST | `/api/roadmaps` | Bearer | Target skill → generated, ordered curriculum |
| GET | `/api/roadmaps` | Bearer | The learner's roadmaps with completion counts |
| GET | `/api/roadmaps/{id}` | Bearer | One roadmap with its topics in teaching order |
| POST | `/api/topics/{topicId}/messages` | Bearer | Send a learner message, get the tutor's reply |
| GET | `/api/topics/{topicId}/messages` | Bearer | Full transcript for a topic |
| POST | `/api/topics/{topicId}/complete` | Bearer | Mark the topic done and refresh learner memory |

Gap analysis is **optional**: a learner who already knows what they want can post straight to
`/api/roadmaps` with `sourceType: "Manual"`. The resume path exists for learners who want the
target picked for them, and feeds its suggestions back into the same endpoint.

All model calls spend the **learner's own key**, so provider failures map to statuses that say
whose problem it is: a rejected key is `400`, the learner's own quota is `429`, a model refusal is
`422`, and only genuine provider outages are `5xx`. Where the vendor sends a usable explanation,
it is passed through verbatim rather than replaced with a generic one.

### Providers

`GET /api/llm-providers` lists what this build can call, so the client never hard-codes the set.

| Provider | Free tier | Notes |
|---|---|---|
| Google Gemini | ✅ | Best quality of the free options |
| Groq | ✅ | Very fast, runs open models |
| Anthropic | — | **A Claude Pro or Max subscription does not include API access**; API credits are billed separately |
| OpenAI | — | Paid credits required |

Anthropic uses its own SDK (adaptive thinking, enforced JSON schemas). Everything else speaks the
OpenAI chat-completions format, so they share one adapter — adding a vendor is usually a base URL
in `LlmProviders`, not a new class.

Where a vendor cannot enforce a JSON schema, roadmap generation asks for JSON in the prompt and
parses the reply tolerantly: the outermost `{…}` is located (ignoring braces inside strings), and
one corrective turn is attempted before giving up. Small models sometimes need that second turn.

Model ids change faster than releases. Resolution order is **the learner's own choice** (optional,
per key) → `Llm:ModelOverrides` in configuration → the built-in default. So a renamed or retired
model can be worked around without a redeploy.

### Token strategy

The transcript is never resent wholesale. Each tutor turn carries only three things: the learner's
rolling summary, the last `Llm:RecentMessageWindow` messages, and the current topic. The summary is
regenerated on the cheap model every `Llm:SummaryRefreshInterval` messages and again when a topic is
completed, so history is compressed rather than replayed. Full transcripts and rolling summaries
live in MongoDB (`conversations`, `learner_memory`); SQL Server holds only structure and progress.

The BYOK key is encrypted with the ASP.NET Data Protection API before it is written to
`AspNetUsers.EncryptedApiKey`, and is never returned over the API — only a masked hint like
`sk-a…9f2c`. Note that the Data Protection keyring is machine-local by default: if it is lost,
stored keys become undecryptable and learners must re-enter them. Persist the keyring to a shared
store (file share, Azure Blob + Key Vault) before running more than one instance.

Connection strings for local SQL Server / MongoDB live in `backend/Codemply.Api/appsettings.json`
(defaults assume `localhost` with Windows integrated auth for SQL Server and no-auth MongoDB on the
default port — adjust for your local setup). The JWT signing key is stored via `dotnet user-secrets`
and is never committed.

### Companion agent

```
cd companion-agent/Codemply.CompanionAgent
dotnet run
```

## Building everything

```
dotnet build            # backend + companion agent
cd frontend && npm run build
```
