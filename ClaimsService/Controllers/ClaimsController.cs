using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClaimsService.Data;
using ClaimsService.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClaimsService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClaimsController(
    ClaimsDbContext database,
    IHttpClientFactory httpClientFactory,
    ILogger<ClaimsController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IEnumerable<Claim>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Claim>>> GetClaims(CancellationToken cancellationToken)
    {
        return await database.Claims
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<Claim>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Claim>> GetClaim(int id, CancellationToken cancellationToken)
    {
        var claim = await database.Claims
            .AsNoTracking()
            .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

        return claim is null ? NotFound() : claim;
    }

    [HttpPost]
    [ProducesResponseType<Claim>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> SubmitClaim(
        SubmitClaimRequest request,
        CancellationToken cancellationToken)
    {
        var policyResult = await GetPolicyAsync(request.PolicyId, cancellationToken);
        if (policyResult.Error is not null)
        {
            return policyResult.Error;
        }

        var policy = policyResult.Policy!;
        if (request.LossDate < policy.StartDate || request.LossDate > policy.EndDate)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Loss date outside policy coverage",
                detail: $"The loss date must be between {policy.StartDate:yyyy-MM-dd} and {policy.EndDate:yyyy-MM-dd}.");
        }

        var claim = new Claim
        {
            PolicyId = request.PolicyId,
            LossDate = request.LossDate,
            LossAmount = request.LossAmount,
            ClaimPayment = Math.Min(
                Math.Max(request.LossAmount - policy.Deductible, 0m),
                policy.CoverageLimit),
            Status = ClaimStatus.Pending
        };

        database.Claims.Add(claim);
        await database.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetClaim), new { id = claim.Id }, claim);
    }

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<Claim>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> ApproveClaim(int id, CancellationToken cancellationToken)
    {
        return ProcessClaimAsync(id, ClaimStatus.Approved, cancellationToken);
    }

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType<Claim>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<IActionResult> RejectClaim(int id, CancellationToken cancellationToken)
    {
        return ProcessClaimAsync(id, ClaimStatus.Rejected, cancellationToken);
    }

    private async Task<IActionResult> ProcessClaimAsync(
        int id,
        ClaimStatus status,
        CancellationToken cancellationToken)
    {
        var claim = await database.Claims
            .FirstOrDefaultAsync(claim => claim.Id == id, cancellationToken);

        if (claim is null)
        {
            return NotFound();
        }

        if (claim.Status != ClaimStatus.Pending)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Claim already processed",
                detail: $"Claim {id} has already been {claim.Status.ToString().ToLowerInvariant()}.");
        }

        claim.Status = status;
        await database.SaveChangesAsync(cancellationToken);

        return Ok(claim);
    }

    private async Task<(PolicyDetails? Policy, IActionResult? Error)> GetPolicyAsync(
        int policyId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClientFactory
                .CreateClient("PolicyService")
                .GetAsync($"api/policies/{policyId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return (null, Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid policy",
                    detail: $"Policy with ID {policyId} does not exist."));
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Policy Service returned status code {StatusCode} while verifying policy {PolicyId}.",
                    (int)response.StatusCode,
                    policyId);

                return (null, PolicyServiceUnavailable());
            }

            var policy = await response.Content.ReadFromJsonAsync<PolicyDetails>(
                cancellationToken: cancellationToken);
            return policy is null
                ? (null, PolicyServiceUnavailable())
                : (policy, null);
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach Policy Service to verify policy {PolicyId}.", policyId);
            return (null, PolicyServiceUnavailable());
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Policy Service returned invalid policy data for policy {PolicyId}.", policyId);
            return (null, PolicyServiceUnavailable());
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Policy Service timed out while verifying policy {PolicyId}.", policyId);
            return (null, PolicyServiceUnavailable());
        }
    }

    private ObjectResult PolicyServiceUnavailable()
    {
        return Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Policy Service unavailable",
            detail: "The claim could not be submitted because policy coverage could not be verified.");
    }

    private sealed record PolicyDetails(
        int Id,
        decimal Deductible,
        decimal CoverageLimit,
        DateOnly StartDate,
        DateOnly EndDate);
}
