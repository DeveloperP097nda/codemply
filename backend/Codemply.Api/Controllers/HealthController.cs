using Codemply.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController(
    CodemplyDbContext dbContext,
    MongoContext mongoContext,
    ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var sqlOk = await CheckAsync(
            () => dbContext.Database.CanConnectAsync(cancellationToken), "SQL Server");

        var mongoOk = await CheckAsync(
            async () =>
            {
                await mongoContext.Database.RunCommandAsync<BsonDocument>(
                    new BsonDocument("ping", 1), cancellationToken: cancellationToken);
                return true;
            }, "MongoDB");

        var body = new
        {
            status = sqlOk && mongoOk ? "healthy" : "degraded",
            sqlServer = sqlOk ? "up" : "down",
            mongoDb = mongoOk ? "up" : "down"
        };

        return sqlOk && mongoOk ? Ok(body) : StatusCode(StatusCodes.Status503ServiceUnavailable, body);
    }

    private async Task<bool> CheckAsync(Func<Task<bool>> probe, string storeName)
    {
        try
        {
            return await probe();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Health probe failed for {Store}", storeName);
            return false;
        }
    }
}
