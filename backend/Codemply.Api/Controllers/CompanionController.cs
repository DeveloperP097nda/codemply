using System.Text.Json;
using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Hubs;
using Codemply.Api.Services.Companion;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/companion")]
public class CompanionController(
    ICompanionService companion,
    CodemplyDbContext dbContext,
    IDiffRequestCoordinator coordinator,
    ILogger<CompanionController> logger) : ControllerBase
{
    private static readonly TimeSpan OnlineWindow = TimeSpan.FromMinutes(2);

    [HttpPost("pair-code")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(PairingCodeResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> CreateCode(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var code = await companion.IssueCodeAsync(userId.Value, cancellationToken);

        return Ok(new PairingCodeResponse { Code = code.Code, ExpiresAt = code.ExpiresAt });
    }

    [HttpPost("pair")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(RedeemPairingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Pair(
        RedeemPairingRequest request, CancellationToken cancellationToken)
    {
        var device = await companion.RedeemAsync(
            request.Code, request.DeviceName ?? "Companion", cancellationToken);

        if (device is null)
        {
            return BadRequest(new { error = "That pairing code is not valid or has expired." });
        }

        logger.LogInformation(
            "Paired companion {DeviceId} for learner {UserId}", device.DeviceId, device.UserId);

        return Ok(new RedeemPairingResponse
        {
            DeviceId = device.DeviceId,
            Token = device.Token,
            DeviceName = device.Name,
        });
    }

    [HttpGet("devices")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(IReadOnlyList<CompanionDeviceResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDevices(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var devices = await dbContext.CompanionDevices
            .AsNoTracking()
            .Where(device => device.UserId == userId.Value)
            .OrderByDescending(device => device.PairedAt)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;

        return Ok(devices.Select(device => new CompanionDeviceResponse
        {
            Id = device.Id,
            Name = device.Name,
            WatchedPath = device.WatchedPath,
            PairedAt = device.PairedAt,
            LastSeenAt = device.LastSeenAt,
            Online = device.LastSeenAt is not null && now - device.LastSeenAt < OnlineWindow,
        }).ToList());
    }

    [HttpDelete("devices/{deviceId:guid}")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unpair(Guid deviceId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var removed = await dbContext.CompanionDevices
            .Where(device => device.Id == deviceId && device.UserId == userId.Value)
            .ExecuteDeleteAsync(cancellationToken);

        return removed == 0 ? NotFound() : NoContent();
    }

    [HttpPost("diffs")]
    [Authorize(AuthenticationSchemes = CompanionAuthenticationHandler.SchemeName)]
    [ProducesResponseType(typeof(CodeSnapshotResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitDiff(
        SubmitDiffRequest request, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var owns = await dbContext.RoadmapTopics.AnyAsync(
            topic => topic.Id == request.RoadmapTopicId && topic.Roadmap.UserId == userId.Value,
            cancellationToken);

        if (!owns)
        {
            return NotFound();
        }

        var snapshot = new CodeSnapshot
        {
            UserId = userId.Value,
            RoadmapTopicId = request.RoadmapTopicId,
            TaskId = request.TaskId,
            Diff = request.Diff,
            FilePaths = JsonSerializer.Serialize(request.FilePaths),
            CapturedAt = DateTimeOffset.UtcNow
        };

        dbContext.CodeSnapshots.Add(snapshot);

        if (!string.IsNullOrWhiteSpace(request.WatchedPath))
        {
            var deviceId = User.FindFirst(CompanionAuthenticationHandler.DeviceIdClaim)?.Value;

            if (Guid.TryParse(deviceId, out var parsed))
            {
                await dbContext.CompanionDevices
                    .Where(device => device.Id == parsed)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            device => device.WatchedPath, request.WatchedPath),
                        cancellationToken);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Stored a {Length}-character diff for topic {TopicId}",
            request.Diff.Length, request.RoadmapTopicId);

        coordinator.Complete(userId.Value, request.RoadmapTopicId);

        return Ok(ToResponse(snapshot));
    }

    [HttpPost("scaffold-result")]
    [Authorize(AuthenticationSchemes = CompanionAuthenticationHandler.SchemeName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult ScaffoldResult(
        [FromServices] IProjectCoordinator projects, ScaffoldResultRequest request)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        projects.CompleteScaffold(userId.Value, request.RoadmapId, request.Written);

        return NoContent();
    }

    [HttpGet("/api/topics/{topicId:guid}/snapshots")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [ProducesResponseType(typeof(IReadOnlyList<CodeSnapshotResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSnapshots(Guid topicId, CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var snapshots = await dbContext.CodeSnapshots
            .AsNoTracking()
            .Where(snapshot =>
                snapshot.UserId == userId.Value && snapshot.RoadmapTopicId == topicId)
            .OrderByDescending(snapshot => snapshot.CapturedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        return Ok(snapshots.Select(ToResponse).ToList());
    }

    internal static CodeSnapshotResponse ToResponse(CodeSnapshot snapshot) => new()
    {
        Id = snapshot.Id,
        RoadmapTopicId = snapshot.RoadmapTopicId,
        TaskId = snapshot.TaskId,
        FilePaths = JsonSerializer.Deserialize<List<string>>(snapshot.FilePaths) ?? [],
        Diff = snapshot.Diff,
        CapturedAt = snapshot.CapturedAt,
        AiReview = snapshot.AiReview,
        Verdict = snapshot.Verdict,
    };
}
