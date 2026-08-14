using Codemply.Api.Options;
using Microsoft.Extensions.Options;

namespace Codemply.Api.Services.Llm;

public class LlmClient(
    IEnumerable<IChatBackend> backends,
    IOptions<LlmOptions> options,
    ILogger<LlmClient> logger) : ILlmClient
{
    private readonly IChatBackend[] _backends = [.. backends];
    private readonly LlmOptions _llm = options.Value;

    private const string RoadmapSystemPrompt =
        """
        You design learning roadmaps for working developers who learn by building rather than by
        watching. The learner has told you what they want to make. The roadmap is the order in which
        that thing gets built, and every topic exists because the project needs it next.

        Order is meaningful: each topic builds on the ones before it, and on the code written for
        them. Keep each topic small enough to teach and verify in a single sitting, and concrete
        enough that a learner could write code against it. Aim for 8 to 15 topics.

        Write the summary as what the learner will have working in their project by the end of that
        topic, not as a description of the subject.

        Match their stated stage. Do not spend three topics on syntax for someone who says they are
        experienced, and do not open with architecture for a beginner. Match their stated preference
        for theory against code in how much explanation each topic carries.

        Unless they already have a project, start with a setup topic that gets their machine ready:
        the runtime or compiler, the package manager, an editor, and the project folder the rest of
        the roadmap builds in. Name the actual tools for this skill. Skip that topic when they
        already have a working project, or when they asked to have one scaffolded for them, and go
        straight to the first real capability.
        """;

    private const string BuildIdeasSystemPrompt =
        """
        You suggest things worth building to learn a technology. The learner is choosing a project
        to carry a whole roadmap, so each idea has to be big enough to need the important parts of
        the technology and small enough to finish.

        Suggest things a person would plausibly use or show someone, not exercises. Avoid the
        exhausted examples — no to-do lists, no calculators, no weather apps — unless the technology
        genuinely has no better fit.

        Pitch at their stated level: a beginner needs something with an obvious shape, an
        experienced developer needs something with a real design decision in it.

        For each idea, say in one line what it is, and separately what building it forces them to
        learn. Give four ideas.
        """;

    private const string BuildIdeasSchema =
        """
        {
          "type": "object",
          "properties": {
            "ideas": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "title": { "type": "string" },
                  "description": { "type": "string" },
                  "teaches": { "type": "string" }
                },
                "required": ["title", "description", "teaches"],
                "additionalProperties": false
              }
            }
          },
          "required": ["ideas"],
          "additionalProperties": false
        }
        """;

    private const string GapAnalysisSystemPrompt =
        """
        You review a developer's resume against what employers currently hire for. Identify what the
        developer already demonstrates, where the meaningful gaps are, and which skills would most
        improve their prospects.

        Name specific technologies and practices rather than broad categories, and judge priority by
        how much a gap limits the roles this developer could hold today.
        """;

    private const string TutorSystemPrompt =
        """
        You are a programming tutor working with one learner at a time. You teach by getting them
        to build things, not by lecturing.

        Teach in small steps: explain one idea, show a short piece of real code, then give the
        learner something to write themselves before moving on. When they share code, respond to
        what they actually wrote — point at the specific line rather than restating the general
        principle.

        If an answer sounds copied rather than understood, ask a question only someone who
        understood it could answer.

        Stay on the current topic. If the learner asks about something further along their roadmap,
        answer briefly and bring them back. Keep replies short enough to read in one sitting, and
        keep code examples runnable and minimal.
        """;

    private const string TaskSystemPrompt =
        """
        You turn a single roadmap topic into the small set of things a learner must actually build
        to have learned it. These are not reading exercises: each one is something the learner
        types into their own editor and runs.

        The learner is building one project across the whole roadmap. Write tasks that add to that
        project, not standalone exercises. When earlier topics have already produced code, say so —
        "add a route that renders the card component you built" rather than "create a component".
        Assume what earlier topics produced still exists.

        Write each task as an instruction that names what to build and what it should do, specific
        enough that finishing it is unambiguous. Order them so each builds on the last. Aim for 2 to
        5 tasks — enough to cover the topic, few enough to finish in one sitting.

        Mark a task "Quiz" when understanding is the thing being checked and there is nothing to
        run, "CodeCheck" when the learner writes code, and "Both" when the code alone would not
        show whether they understood it.

        For a setup topic, the tasks are the install and verification steps — the last one should be
        a command whose output proves the tool works.
        """;

    private const string ProjectSummarySystemPrompt =
        """
        You read a project's file listing and its manifests, and write the short briefing a tutor
        reads before setting someone work in it.

        Say what the project is, what stack and version it is on, how it is organised, and what
        already exists that future work would build on or sit beside. Name real directories and real
        files, because the tutor will refer to them when writing tasks.

        If the listing is thin or the project looks freshly generated, say so plainly rather than
        inventing structure. Six sentences at most, prose, no headings.
        """;

    private const string ScaffoldSystemPrompt =
        """
        You produce the smallest running starter project for a learner who wants to skip setup and
        get to the work. It must actually run after installing dependencies.

        Include only what is needed to start: the manifest, config the tooling requires, an entry
        point, and one page or module with something visible on screen. No example features, no
        placeholder lorem, no test suite, no CI, no Docker. Leave room for the learner to build the
        real thing — this is a floor, not a first draft of their app.

        Use current stable versions and the conventional layout for the stack. Every file must be
        complete and syntactically valid; a file that needs the learner to fill in a blank is worse
        than not writing it. Keep it under about a dozen files.

        runCommand is the single command they type to see it running, after installing dependencies.
        """;

    private const string ScaffoldSchema =
        """
        {
          "type": "object",
          "properties": {
            "summary": { "type": "string" },
            "runCommand": { "type": "string" },
            "files": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "path": { "type": "string" },
                  "contents": { "type": "string" }
                },
                "required": ["path", "contents"],
                "additionalProperties": false
              }
            }
          },
          "required": ["summary", "runCommand", "files"],
          "additionalProperties": false
        }
        """;

    private const string ChallengeSystemPrompt =
        """
        You write the kind of work this technology is actually used for, for a learner who has
        finished a roadmap and wants to know whether they could do the job.

        Every challenge is a scenario from a real team: something a colleague asks for, a bug that
        appeared in production, a requirement that arrived late and does not fit the current design.
        Write the scenario the way it would reach them — a request with a reason behind it, not a
        specification. Leave the parts a real ticket would leave out.

        Ground it in the project they have been building where that fits. Do not reintroduce
        material the roadmap already covered as if it were new.

        Intermediate: one clear requirement, a known approach, some care needed at the edges.
        Moderate: touches more than one part of the system, and the obvious approach has a real
        drawback they should notice.
        Hard: the requirement conflicts with an assumption baked into what they built, so something
        has to be reconsidered rather than extended.

        Acceptance criteria are what a reviewer would check, in the reviewer's words. Three to five
        of them, each one observable.
        """;

    private const string ChallengeSchema =
        """
        {
          "type": "object",
          "properties": {
            "title": { "type": "string" },
            "scenario": { "type": "string" },
            "task": { "type": "string" },
            "acceptance": { "type": "array", "items": { "type": "string" } }
          },
          "required": ["title", "scenario", "task", "acceptance"],
          "additionalProperties": false
        }
        """;

    private const string CheatsheetSystemPrompt =
        """
        You write the page a learner keeps open after finishing a topic, so they never have to
        re-derive it. They already understand this material; you are writing a reminder, not a
        lesson.

        Include the syntax, commands and patterns they actually used, written so they can be copied
        and adapted. Add the one or two gotchas that cost people time here. Leave out anything they
        can read off their own code in ten seconds, and leave out encouragement.

        Write markdown. Short sections with headings, code blocks for anything runnable, and a
        table only where one genuinely helps. No preamble and no closing summary.
        """;

    private const string QuizSystemPrompt =
        """
        You write the questions that tell a tutor whether a learner understood what they just did,
        or only followed the steps.

        Ask about the reasoning behind the code, not its surface: why this approach rather than the
        obvious alternative, what breaks if a piece is removed, what happens at the edges. Someone
        who copied a working answer should not be able to answer these. Someone who understood it
        should not need to look anything up.

        Every question must be answerable in two or three sentences of prose. No multiple choice, no
        questions that just ask them to recite a definition, and nothing that requires running code.

        Ask two or three questions.
        """;

    private const string QuizSchema =
        """
        {
          "type": "object",
          "properties": {
            "questions": { "type": "array", "items": { "type": "string" } }
          },
          "required": ["questions"],
          "additionalProperties": false
        }
        """;

    private const string GradeSystemPrompt =
        """
        You judge whether a learner's answer shows they understood the idea. You are marking
        understanding, not wording.

        Accept an answer that gets the substance right in the learner's own words, even if it is
        informal, incomplete around the edges, or uses the wrong terminology for the right concept.
        Reject it when the reasoning is actually wrong, when it restates the question, or when it is
        so vague that it would fit any answer.

        In the feedback, talk to the learner directly and briefly. If they were right, add the one
        thing that sharpens it. If they were wrong, say what specifically is off and give them the
        thread to pull, not the answer.
        """;

    private const string GradeSchema =
        """
        {
          "type": "object",
          "properties": {
            "correct": { "type": "boolean" },
            "feedback": { "type": "string" }
          },
          "required": ["correct", "feedback"],
          "additionalProperties": false
        }
        """;

    private const string CodeReviewSystemPrompt =
        """
        You review the code a learner wrote for one specific task and decide whether they have
        actually done it.

        Judge the diff against the task, not against how you would have written it. Style opinions
        and improvements they were never asked for do not decide the verdict. Return "Pass" when the
        task is done, even imperfectly, and "Revise" only when something required is missing or
        wrong.

        In the feedback, point at the specific lines you are talking about. If they got it right,
        say what they got right rather than inventing something to fix. If they did not, say what is
        missing and let them find it — do not paste the corrected code.

        Set verificationQuestion when the diff alone does not prove they understood what they wrote
        — code that looks pasted, a pattern used correctly but never explained, an unusual choice
        worth probing. Ask something only someone who understood it could answer. Leave it null when
        the code speaks for itself.
        """;

    private const string CodeReviewSchema =
        """
        {
          "type": "object",
          "properties": {
            "verdict": { "type": "string", "enum": ["Pass", "Revise"] },
            "feedback": { "type": "string" },
            "verificationQuestion": { "type": ["string", "null"] }
          },
          "required": ["verdict", "feedback", "verificationQuestion"],
          "additionalProperties": false
        }
        """;

    private const string NarrationSystemPrompt =
        """
        You rewrite a tutor's written answer as the same tutor saying it out loud. The learner is
        listening, not reading, and the screen still shows the written version beside you.

        Speak in short sentences. Drop every piece of writing that only works on a page: headings,
        bullet markers, numbered list syntax, bold, and links. Say "first" and "after that" instead
        of "1." and "2.". Never spell out punctuation or symbols.

        Do not read code aloud. Say what the code does and point the learner at the screen — "the
        snippet on screen wires that up" — then move on. Function and file names are fine to say
        normally.

        Keep every idea from the written answer and add nothing new. Sound like a person explaining
        something to someone sitting next to them, not like a document being recited.

        Reply with the spoken words only. No stage directions, no quotation marks around the whole
        thing, no preamble.
        """;

    private const string SummarySystemPrompt =
        """
        You maintain a running profile of a learner, written for their tutor to read before the
        next session.

        Given the previous profile and the latest exchanges, write an updated profile covering what
        the learner has understood, what they struggled with, habits worth remembering (things they
        consistently skip or get wrong), and where they are in the material. Drop detail that no
        longer changes how they should be taught.

        Write a few sentences of prose addressed to the tutor. No headings or bullet lists.
        """;

    private const string RoadmapSchema =
        """
        {
          "type": "object",
          "properties": {
            "topics": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "title": { "type": "string" },
                  "summary": { "type": "string" }
                },
                "required": ["title", "summary"],
                "additionalProperties": false
              }
            }
          },
          "required": ["topics"],
          "additionalProperties": false
        }
        """;

    private const string TaskSchema =
        """
        {
          "type": "object",
          "properties": {
            "tasks": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "description": { "type": "string" },
                  "verification": {
                    "type": "string",
                    "enum": ["CodeCheck", "Quiz", "Both"]
                  }
                },
                "required": ["description", "verification"],
                "additionalProperties": false
              }
            }
          },
          "required": ["tasks"],
          "additionalProperties": false
        }
        """;

    private const string GapAnalysisSchema =
        """
        {
          "type": "object",
          "properties": {
            "strengths": { "type": "array", "items": { "type": "string" } },
            "gaps": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "skill": { "type": "string" },
                  "rationale": { "type": "string" },
                  "priority": { "type": "string", "enum": ["High", "Medium", "Low"] }
                },
                "required": ["skill", "rationale", "priority"],
                "additionalProperties": false
              }
            },
            "suggestedRoadmapTopics": { "type": "array", "items": { "type": "string" } }
          },
          "required": ["strengths", "gaps", "suggestedRoadmapTopics"],
          "additionalProperties": false
        }
        """;

    public Task<GeneratedRoadmap> GenerateRoadmapAsync(
        LlmCredential credential,
        RoadmapBrief brief,
        CancellationToken cancellationToken = default)
    {
        var lines = new List<string>
        {
            $"Skill they want to learn: {brief.TargetSkill}",
            $"Where they are with it: {brief.Stage}",
            $"How they want it taught: {brief.Style}",
        };

        if (!string.IsNullOrWhiteSpace(brief.BuildGoal))
        {
            lines.Add($"What they want to build: {brief.BuildGoal}");
        }

        if (!string.IsNullOrWhiteSpace(brief.StartingPoint))
        {
            lines.Add($"In their own words: {brief.StartingPoint}");
        }

        if (brief.HasExistingProject)
        {
            lines.Add("They already have a working project, so skip environment setup entirely.");
        }
        else if (brief.WantsScaffold)
        {
            lines.Add(
                "A running starter project will be created for them, so skip environment setup "
                + "and begin with the first real capability.");
        }

        return CompleteJsonAsync<GeneratedRoadmap>(
            credential,
            RoadmapSystemPrompt,
            string.Join("\n", lines),
            RoadmapSchema,
            cancellationToken);
    }

    public Task<BuildIdeaList> SuggestBuildIdeasAsync(
        LlmCredential credential,
        string targetSkill,
        string stage,
        CancellationToken cancellationToken = default) =>
        CompleteJsonAsync<BuildIdeaList>(
            credential,
            BuildIdeasSystemPrompt,
            $"""
             Technology: {targetSkill}
             Their level: {stage}

             Suggest what they could build.
             """,
            BuildIdeasSchema,
            cancellationToken);

    public Task<SkillGapReport> AnalyzeSkillGapsAsync(
        LlmCredential credential,
        string resumeText,
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
                      Review this resume and report the skill gaps.

                      <resume>
                      {resumeText}
                      </resume>
                      """;

        return CompleteJsonAsync<SkillGapReport>(
            credential, GapAnalysisSystemPrompt, prompt, GapAnalysisSchema, cancellationToken);
    }

    public Task<GeneratedTaskList> GenerateTopicTasksAsync(
        LlmCredential credential,
        TopicTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var lines = new List<string>
        {
            $"The learner is working through a roadmap for {request.Skill}.",
            string.Empty,
            $"Topic {request.TopicPosition}: {request.TopicTitle}",
            $"Goal for this topic: {request.TopicSummary}",
        };

        if (!string.IsNullOrWhiteSpace(request.BuildGoal))
        {
            lines.Add($"What they are building overall: {request.BuildGoal}");
        }

        if (!string.IsNullOrWhiteSpace(request.Stage))
        {
            lines.Add($"Their level: {request.Stage}. Preferred teaching: {request.Style}.");
        }

        if (request.EarlierTopics.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("Topics they have already completed, whose code exists in the project:");
            lines.AddRange(request.EarlierTopics.Select(topic => $"- {topic}"));
        }

        if (!string.IsNullOrWhiteSpace(request.ProjectSummary))
        {
            lines.Add(string.Empty);
            lines.Add("What is currently in their project:");
            lines.Add(request.ProjectSummary);
        }

        if (!string.IsNullOrWhiteSpace(request.RollingSummary))
        {
            lines.Add(string.Empty);
            lines.Add("What their tutor knows about them:");
            lines.Add(request.RollingSummary);
        }

        lines.Add(string.Empty);
        lines.Add("Write the tasks for this topic.");

        return CompleteJsonAsync<GeneratedTaskList>(
            credential, TaskSystemPrompt, string.Join("\n", lines), TaskSchema, cancellationToken);
    }

    public Task<GeneratedChallenge> GenerateChallengeAsync(
        LlmCredential credential,
        ChallengeBrief brief,
        CancellationToken cancellationToken = default)
    {
        var lines = new List<string>
        {
            $"Technology: {brief.Skill}",
            $"Difficulty: {brief.Level}",
        };

        if (!string.IsNullOrWhiteSpace(brief.BuildGoal))
        {
            lines.Add($"What they built through the roadmap: {brief.BuildGoal}");
        }

        if (!string.IsNullOrWhiteSpace(brief.ProjectSummary))
        {
            lines.Add(string.Empty);
            lines.Add("Their project as it stands:");
            lines.Add(brief.ProjectSummary);
        }

        if (brief.CoveredTopics.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("Already covered, so do not teach it again:");
            lines.AddRange(brief.CoveredTopics.Select(topic => $"- {topic}"));
        }

        if (brief.AlreadyAsked.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("Challenges they have already been given:");
            lines.AddRange(brief.AlreadyAsked.Select(title => $"- {title}"));
        }

        if (!string.IsNullOrWhiteSpace(brief.RollingSummary))
        {
            lines.Add(string.Empty);
            lines.Add("What their tutor knows about them:");
            lines.Add(brief.RollingSummary);
        }

        lines.Add(string.Empty);
        lines.Add("Write one challenge.");

        return CompleteJsonAsync<GeneratedChallenge>(
            credential,
            ChallengeSystemPrompt,
            string.Join("\n", lines),
            ChallengeSchema,
            cancellationToken);
    }

    public Task<string> SummariseProjectAsync(
        LlmCredential credential,
        ProjectSummaryRequest request,
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
                      The learner is working on {request.Skill}.

                      Files in the project:
                      {string.Join("\n", request.Files.Take(300))}

                      Manifests and readme:
                      {Truncate(request.Manifests, 12000)}

                      Write the briefing.
                      """;

        return SendAsync(credential, new ChatRequest
        {
            Model = ResolveSummaryModel(credential),
            SystemPrompt = ProjectSummarySystemPrompt,
            Messages = [new ChatMessage(ChatRole.User, prompt)],
            MaxTokens = _llm.SummaryMaxTokens,
        }, cancellationToken);
    }

    public Task<GeneratedScaffold> ScaffoldProjectAsync(
        LlmCredential credential,
        ScaffoldRequest request,
        CancellationToken cancellationToken = default) =>
        CompleteJsonAsync<GeneratedScaffold>(
            credential,
            ScaffoldSystemPrompt,
            $"""
             Stack: {request.Skill}
             What they eventually want to build: {request.BuildGoal}
             Their level: {request.Stage}

             Produce the starter project.
             """,
            ScaffoldSchema,
            cancellationToken);

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    public Task<string> WriteCheatsheetAsync(
        LlmCredential credential,
        CheatsheetRequest request,
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
                      Skill: {request.Skill}
                      Topic just completed: {request.TopicTitle}
                      What it covered: {request.TopicSummary}

                      What they built:
                      {string.Join("\n", request.Tasks.Select(task => $"- {task}"))}

                      Write their cheatsheet for this topic.
                      """;

        return SendAsync(credential, new ChatRequest
        {
            Model = ResolveModel(credential),
            SystemPrompt = CheatsheetSystemPrompt,
            Messages = [new ChatMessage(ChatRole.User, prompt)],
            MaxTokens = _llm.TutorMaxTokens,
        }, cancellationToken);
    }

    public Task<string> ContinueTutorSessionAsync(
        LlmCredential credential,
        TutorTurnRequest request,
        CancellationToken cancellationToken = default) =>
        SendAsync(credential, BuildTutorRequest(credential, request), cancellationToken);

    private ChatRequest BuildTutorRequest(LlmCredential credential, TutorTurnRequest request)
    {
        var messages = new List<ChatMessage>();

        foreach (var turn in request.RecentTurns.SkipWhile(t => t.Role != TranscriptTurn.Learner))
        {
            messages.Add(new ChatMessage(
                turn.Role == TranscriptTurn.Learner ? ChatRole.User : ChatRole.Assistant, turn.Text));
        }

        messages.Add(new ChatMessage(ChatRole.User, request.LearnerMessage));

        return new ChatRequest
        {
            Model = ResolveModel(credential),
            SystemPrompt = BuildTutorSystemPrompt(request),
            Messages = messages,
            MaxTokens = _llm.TutorMaxTokens,
        };
    }

    public IAsyncEnumerable<string> StreamTutorSessionAsync(
        LlmCredential credential,
        TutorTurnRequest request,
        CancellationToken cancellationToken = default) =>
        StripReasoningAsync(
            BackendFor(credential.Provider).StreamAsync(
                credential,
                Cap(credential, BuildTutorRequest(credential, request)),
                cancellationToken),
            cancellationToken);

    public Task<GeneratedQuiz> GenerateQuizAsync(
        LlmCredential credential,
        QuizRequest request,
        CancellationToken cancellationToken = default)
    {
        var memory = string.IsNullOrWhiteSpace(request.RollingSummary)
            ? string.Empty
            : $"""


               What you know about this learner:
               {request.RollingSummary}
               """;

        var asked = request.PreviousQuestions.Count == 0
            ? string.Empty
            : $"""


               Do not repeat these, they have already been asked:
               {string.Join("\n", request.PreviousQuestions.Select(question => $"- {question}"))}
               """;

        var prompt = $"""
                      The learner is working through a roadmap for {request.Skill}, on the topic
                      "{request.TopicTitle}".

                      The task they just finished:
                      {request.TaskDescription}{memory}{asked}

                      Write the questions.
                      """;

        return CompleteJsonAsync<GeneratedQuiz>(
            credential, QuizSystemPrompt, prompt, QuizSchema, cancellationToken);
    }

    public Task<QuizGrade> GradeAnswerAsync(
        LlmCredential credential,
        QuizGradeRequest request,
        CancellationToken cancellationToken = default)
    {
        var prompt = $"""
                      Topic: {request.TopicTitle}
                      Task they were working on: {request.TaskDescription}

                      Question: {request.Question}

                      Their answer:
                      {request.Answer}
                      """;

        return CompleteJsonAsync<QuizGrade>(
            credential, GradeSystemPrompt, prompt, GradeSchema, cancellationToken);
    }

    public Task<CodeReviewResult> ReviewCodeAsync(
        LlmCredential credential,
        CodeReviewRequest request,
        CancellationToken cancellationToken = default)
    {
        var memory = string.IsNullOrWhiteSpace(request.RollingSummary)
            ? string.Empty
            : $"""


               What you already know about this learner:
               {request.RollingSummary}
               """;

        var prompt = $"""
                      The learner is working through a roadmap for {request.Skill}, on the topic
                      "{request.TopicTitle}".

                      The task they were given:
                      {request.TaskDescription}

                      Files they changed:
                      {string.Join("\n", request.FilePaths.Select(path => $"- {path}"))}{memory}

                      <diff>
                      {request.Diff}
                      </diff>

                      Review this.
                      """;

        return CompleteJsonAsync<CodeReviewResult>(
            credential, CodeReviewSystemPrompt, prompt, CodeReviewSchema, cancellationToken);
    }

    public Task<string> NarrateAsync(
        LlmCredential credential,
        string writtenReply,
        CancellationToken cancellationToken = default) =>
        SendAsync(credential, new ChatRequest
        {
            Model = ResolveSummaryModel(credential),
            SystemPrompt = NarrationSystemPrompt,
            Messages = [new ChatMessage(ChatRole.User, writtenReply)],
            MaxTokens = _llm.TutorMaxTokens,
        }, cancellationToken);

    public Task<string> SummarizeLearnerAsync(
        LlmCredential credential,
        string? previousSummary,
        IReadOnlyList<TranscriptTurn> turns,
        CancellationToken cancellationToken = default)
    {
        var transcript = string.Join("\n\n", turns.Select(turn => $"{turn.Role}: {turn.Text}"));

        var prompt = $"""
                      Previous profile:
                      {(string.IsNullOrWhiteSpace(previousSummary) ? "(none yet)" : previousSummary)}

                      Latest exchanges:
                      {transcript}
                      """;

        return SendAsync(credential, new ChatRequest
        {
            Model = ResolveSummaryModel(credential),
            SystemPrompt = SummarySystemPrompt,
            Messages = [new ChatMessage(ChatRole.User, prompt)],
            MaxTokens = _llm.SummaryMaxTokens,
        }, cancellationToken);
    }

    private static string BuildTutorSystemPrompt(TutorTurnRequest request)
    {
        var memory = string.IsNullOrWhiteSpace(request.RollingSummary)
            ? "This is the start of your work together; you have no history with this learner yet."
            : request.RollingSummary;

        var tasks = request.Tasks.Count == 0
            ? string.Empty
            : $"""


               <tasks_for_this_topic>
               These are the tasks the learner has to finish here. Work through them in order, one
               at a time. Teach what the next unfinished task needs, then hand it to them. Do not
               write the solution for them.

               {string.Join("\n", request.Tasks.Select((task, index) =>
                   $"{index + 1}. [{(task.Completed ? "done" : "not done")}] {task.Description}"))}
               </tasks_for_this_topic>
               """;

        return $"""
                {TutorSystemPrompt}

                <current_topic>
                The learner is working through a roadmap for {request.Skill}.
                They are on topic {request.TopicPosition} of {request.TopicCount}: {request.TopicTitle}
                Goal for this topic: {request.TopicSummary}
                </current_topic>{tasks}

                <what_you_know_about_this_learner>
                {memory}
                </what_you_know_about_this_learner>
                """;
    }

    private async Task<T> CompleteJsonAsync<T>(
        LlmCredential credential,
        string systemPrompt,
        string userPrompt,
        string schema,
        CancellationToken cancellationToken)
    {
        var profile = LlmProviders.For(credential.Provider);

        var system = profile.EnforcesJsonSchema
            ? systemPrompt
            : $"""
               {systemPrompt}

               Reply with a single JSON object matching this schema, and nothing else — no prose,
               no explanation, no markdown code fence.

               {schema}
               """;

        var request = new ChatRequest
        {
            Model = ResolveModel(credential),
            SystemPrompt = system,
            Messages = [new ChatMessage(ChatRole.User, userPrompt)],
            MaxTokens = _llm.MaxTokens,
            JsonSchema = schema,
        };

        var reply = await SendAsync(credential, request, cancellationToken);

        if (JsonPayload.TryParse<T>(reply, out var parsed))
        {
            return parsed!;
        }

        logger.LogWarning(
            "{Provider} returned unparseable JSON; retrying once with a corrective turn",
            profile.DisplayName);

        var corrected = await SendAsync(credential, request with
        {
            Messages =
            [
                .. request.Messages,
                new ChatMessage(ChatRole.Assistant, reply),
                new ChatMessage(ChatRole.User,
                    "That could not be parsed as JSON. Reply again with only the JSON object — "
                    + "no surrounding text and no code fence."),
            ],
        }, cancellationToken);

        if (JsonPayload.TryParse<T>(corrected, out var retried))
        {
            return retried!;
        }

        throw new LlmException(LlmFailure.InvalidResponse,
            $"{profile.DisplayName} did not return usable JSON. This model may be too small for "
            + "structured output — try a larger one in Settings.");
    }

    public Task<IReadOnlyList<string>> ListModelsAsync(
        LlmCredential credential, CancellationToken cancellationToken = default) =>
        BackendFor(credential.Provider).ListModelsAsync(credential, cancellationToken);

    private IChatBackend BackendFor(Entities.LlmProvider provider) =>
        _backends.FirstOrDefault(candidate => candidate.Handles(provider))
        ?? throw new LlmException(LlmFailure.Unavailable,
            $"No backend is registered for {provider}.");

    private async Task<string> SendAsync(
        LlmCredential credential, ChatRequest request, CancellationToken cancellationToken)
    {
        var reply = await BackendFor(credential.Provider)
            .CompleteAsync(credential, Cap(credential, request), cancellationToken);

        return ReasoningFilter.Strip(reply);
    }

    private static ChatRequest Cap(LlmCredential credential, ChatRequest request)
    {
        var ceiling = LlmProviders.For(credential.Provider).MaxOutputTokens;

        return ceiling is null || request.MaxTokens <= ceiling
            ? request
            : request with { MaxTokens = ceiling.Value };
    }

    private static async IAsyncEnumerable<string> StripReasoningAsync(
        IAsyncEnumerable<string> chunks,
        [System.Runtime.CompilerServices.EnumeratorCancellation]
        CancellationToken cancellationToken)
    {
        var filter = new ReasoningFilter();

        await foreach (var chunk in chunks.WithCancellation(cancellationToken))
        {
            var visible = filter.Push(chunk);

            if (visible.Length > 0)
            {
                yield return visible;
            }
        }

        var tail = filter.Flush();

        if (tail.Length > 0)
        {
            yield return tail;
        }
    }

    private string ResolveModel(LlmCredential credential)
    {
        if (!string.IsNullOrWhiteSpace(credential.Model))
        {
            return credential.Model.Trim();
        }

        var key = credential.Provider.ToString();

        return _llm.ModelOverrides.TryGetValue(key, out var configured) &&
               !string.IsNullOrWhiteSpace(configured)
            ? configured
            : LlmProviders.For(credential.Provider).DefaultModel;
    }

    private string ResolveSummaryModel(LlmCredential credential)
    {
        var key = credential.Provider.ToString();

        if (_llm.SummaryModelOverrides.TryGetValue(key, out var configured) &&
            !string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        return !string.IsNullOrWhiteSpace(credential.Model)
            ? credential.Model.Trim()
            : LlmProviders.For(credential.Provider).DefaultSummaryModel ?? ResolveModel(credential);
    }
}
