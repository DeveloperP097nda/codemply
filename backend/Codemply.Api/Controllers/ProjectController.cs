using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Hubs;
using Codemply.Api.Services;
using Codemply.Api.Services.Companion;
using Codemply.Api.Services.Llm;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/roadmaps/{roadmapId:guid}/project")]
public class ProjectController(
    CodemplyDbContext dbContext,
    ILlmClient llmClient,
    IProjectCoordinator projects,
    IApiKeyResolver resolver,
    ILogger<ProjectController> logger) : LlmControllerBase(resolver)
{
    [HttpGet]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ProjectStateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetState(Guid roadmapId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await LoadAsync(userId.Value, roadmapId, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        var online = await dbContext.CompanionDevices.AnyAsync(
            device => device.UserId == userId.Value &&
                      device.LastSeenAt != null &&
                      device.LastSeenAt > DateTimeOffset.UtcNow.AddMinutes(-2),
            cancellationToken);

        return Ok(ToResponse(roadmap, online));
    }

    [HttpPut("path")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ProjectStateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetPath(
        Guid roadmapId, SetProjectPathRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await LoadAsync(userId.Value, roadmapId, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        roadmap.ProjectPath = request.Path.Trim();

        if (roadmap.ProjectMode == ProjectMode.None)
        {
            roadmap.ProjectMode = ProjectMode.FromScratch;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(ToResponse(roadmap, true));
    }

    [HttpPost("scan")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ProjectStateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Scan(Guid roadmapId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await LoadAsync(userId.Value, roadmapId, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(roadmap.ProjectPath))
        {
            return BadRequest(new { error = "Set a project folder for this roadmap first." });
        }

        var arrived = await projects.RequestScanAsync(
            userId.Value, roadmapId, roadmap.ProjectPath, TimeSpan.FromSeconds(30));

        if (!arrived)
        {
            return BadRequest(new
            {
                error = "The companion agent did not answer. Is it running and paired?"
            });
        }

        await dbContext.Entry(roadmap).ReloadAsync(cancellationToken);

        return Ok(ToResponse(roadmap, true));
    }

    [HttpPost("scaffold")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(ScaffoldResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Scaffold(Guid roadmapId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await LoadAsync(userId.Value, roadmapId, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(roadmap.ProjectPath))
        {
            return BadRequest(new { error = "Set a project folder for this roadmap first." });
        }

        var (credential, problem) = await ResolveCredentialAsync(cancellationToken);

        if (problem is not null)
        {
            return problem;
        }

        GeneratedScaffold scaffold;

        try
        {
            scaffold = await llmClient.ScaffoldProjectAsync(credential!, new ScaffoldRequest
            {
                Skill = roadmap.Topic,
                BuildGoal = roadmap.BuildGoal ?? $"Learn {roadmap.Topic}",
                Stage = roadmap.Stage.ToString()
            }, cancellationToken);
        }
        catch (LlmException ex)
        {
            logger.LogWarning(ex, "Scaffold generation failed for roadmap {RoadmapId}", roadmapId);

            return MapLlmFailure(ex);
        }

        var files = scaffold.Files
            .Where(file => !string.IsNullOrWhiteSpace(file.Path))
            .ToDictionary(file => file.Path.Trim(), file => file.Contents);

        if (files.Count == 0)
        {
            return BadRequest(new { error = "The model returned no files. Please try again." });
        }

        var written = await projects.WriteScaffoldAsync(
            userId.Value, roadmapId, roadmap.ProjectPath, files, TimeSpan.FromSeconds(30));

        if (written is null)
        {
            return BadRequest(new
            {
                error = "The companion agent did not answer. Is it running and paired?"
            });
        }

        roadmap.ProjectMode = ProjectMode.Scaffold;
        roadmap.ProjectSummary = scaffold.Summary.Trim();
        roadmap.ProjectSummarisedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Scaffolded {FileCount} files into roadmap {RoadmapId}", written.Count, roadmapId);

        return Ok(new ScaffoldResponse
        {
            Summary = scaffold.Summary.Trim(),
            RunCommand = scaffold.RunCommand.Trim(),
            Files = written,
        });
    }

    [HttpPost("/api/companion/scan")]
    [Authorize(AuthenticationSchemes = CompanionAuthenticationHandler.SchemeName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ReceiveScan(
        SubmitScanRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var roadmap = await LoadAsync(userId.Value, request.RoadmapId, cancellationToken);

        if (roadmap is null)
        {
            return NotFound();
        }

        var resolution = await KeyResolver.ResolveAsync(userId.Value, cancellationToken);

        if (resolution.State == ApiKeyState.Ok)
        {
            try
            {
                roadmap.ProjectSummary = request.LooksEmpty
                    ? "The folder is empty. Nothing has been built yet."
                    : (await llmClient.SummariseProjectAsync(
                        resolution.Credential!,
                        new ProjectSummaryRequest
                        {
                            Skill = roadmap.Topic,
                            Files = request.Files,
                            Manifests = request.Manifests
                        },
                        cancellationToken)).Trim();

                roadmap.ProjectSummarisedAt = DateTimeOffset.UtcNow;

                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (LlmException ex)
            {
                logger.LogWarning(ex, "Project summary failed for roadmap {RoadmapId}",
                    request.RoadmapId);
            }
        }

        projects.CompleteScan(userId.Value, request.RoadmapId);

        return NoContent();
    }

    private Task<Roadmap?> LoadAsync(
        Guid userId, Guid roadmapId, CancellationToken cancellationToken) =>
        dbContext.Roadmaps.FirstOrDefaultAsync(
            roadmap => roadmap.Id == roadmapId && roadmap.UserId == userId, cancellationToken);

    private static ProjectStateResponse ToResponse(Roadmap roadmap, bool online) => new()
    {
        RoadmapId = roadmap.Id,
        ProjectPath = roadmap.ProjectPath,
        ProjectMode = roadmap.ProjectMode.ToString(),
        ProjectSummary = roadmap.ProjectSummary,
        SummarisedAt = roadmap.ProjectSummarisedAt,
        CompanionOnline = online,
    };
}
