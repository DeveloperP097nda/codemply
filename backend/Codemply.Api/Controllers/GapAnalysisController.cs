using Codemply.Api.Contracts;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/gap-analysis")]
[Authorize]
public class GapAnalysisController(
    ILlmClient llmClient,
    IApiKeyResolver keyResolver,
    ILogger<GapAnalysisController> logger) : LlmControllerBase(keyResolver)
{
    [HttpPost]
    [ProducesResponseType(typeof(GapAnalysisResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Analyze(
        GapAnalysisRequest request,
        CancellationToken cancellationToken)
    {
        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        SkillGapReport report;

        try
        {
            report = await llmClient.AnalyzeSkillGapsAsync(credential!, request.ResumeText, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Gap analysis failed for learner {UserId}", User.GetUserId());

            return MapLlmFailure(ex);
        }

        return Ok(new GapAnalysisResponse
        {
            Strengths = report.Strengths,
            Gaps = report.Gaps.Select(gap => new SkillGapResponse
            {
                Skill = gap.Skill,
                Rationale = gap.Rationale,
                Priority = gap.Priority
            }).ToList(),
            SuggestedRoadmapTopics = report.SuggestedRoadmapTopics
        });
    }
}
