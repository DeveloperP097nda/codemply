using Codemply.Api.Contracts;
using Codemply.Api.Data;
using Codemply.Api.Entities;
using Codemply.Api.Extensions;
using Codemply.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Codemply.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ITokenService tokenService,
    CodemplyDbContext dbContext,
    ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        logger.LogInformation("Registered learner {UserId}", user.Id);

        return Ok(BuildAuthResponse(user));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            return Unauthorized(new { error = "Invalid email or password." });
        }

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return StatusCode(StatusCodes.Status423Locked,
                new { error = "Account temporarily locked after repeated failed attempts." });
        }

        if (!result.Succeeded)
        {
            return Unauthorized(new { error = "Invalid email or password." });
        }

        return Ok(BuildAuthResponse(user));
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var user = await userManager.FindByIdAsync(userId.Value.ToString());

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(new CurrentUserResponse
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty,
            SubscriptionTier = user.SubscriptionTier.ToString(),
            CreatedAt = user.CreatedAt,
            HasApiKey = user.UseLocalLlm || await dbContext.UserApiKeys
                .AnyAsync(key => key.UserId == user.Id)
        });
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var userId = User.GetUserId();

        if (userId is null)
        {
            return Unauthorized();
        }

        var user = await userManager.FindByIdAsync(userId.Value.ToString());

        if (user is null)
        {
            return Unauthorized();
        }

        var result = await userManager.ChangePasswordAsync(
            user, request.CurrentPassword, request.NewPassword);

        if (result.Succeeded)
        {
            logger.LogInformation("Changed password for learner {UserId}", user.Id);

            return NoContent();
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(
                error.Code == "PasswordMismatch" ? nameof(request.CurrentPassword) : string.Empty,
                error.Code == "PasswordMismatch"
                    ? "That is not your current password."
                    : error.Description);
        }

        return ValidationProblem(ModelState);
    }

    private AuthResponse BuildAuthResponse(ApplicationUser user)
    {
        var (accessToken, expiresAt) = tokenService.CreateAccessToken(user);

        return new AuthResponse
        {
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        };
    }
}
