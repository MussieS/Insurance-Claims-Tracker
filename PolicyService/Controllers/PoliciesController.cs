using System.Net;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PolicyService.Data;
using PolicyService.Models;

namespace PolicyService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PoliciesController(
    PolicyDbContext database,
    IHttpClientFactory httpClientFactory,
    ILogger<PoliciesController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IEnumerable<Policy>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Policy>>> GetPolicies(CancellationToken cancellationToken)
    {
        return await database.Policies
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<Policy>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Policy>> GetPolicy(int id, CancellationToken cancellationToken)
    {
        var policy = await database.Policies
            .AsNoTracking()
            .FirstOrDefaultAsync(policy => policy.Id == id, cancellationToken);

        return policy is null ? NotFound() : policy;
    }

    [HttpPost]
    [ProducesResponseType<Policy>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreatePolicy(Policy policy, CancellationToken cancellationToken)
    {
        var customerError = await VerifyCustomerExistsAsync(policy.CustomerId, cancellationToken);
        if (customerError is not null)
        {
            return customerError;
        }

        database.Policies.Add(policy);
        await database.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetPolicy), new { id = policy.Id }, policy);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> UpdatePolicy(
        int id,
        Policy policy,
        CancellationToken cancellationToken)
    {
        if (id != policy.Id)
        {
            return BadRequest("The policy ID in the URL must match the ID in the request body.");
        }

        if (!await database.Policies.AnyAsync(policy => policy.Id == id, cancellationToken))
        {
            return NotFound();
        }

        var customerError = await VerifyCustomerExistsAsync(policy.CustomerId, cancellationToken);
        if (customerError is not null)
        {
            return customerError;
        }

        database.Entry(policy).State = EntityState.Modified;
        await database.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePolicy(int id, CancellationToken cancellationToken)
    {
        var policy = await database.Policies
            .FirstOrDefaultAsync(policy => policy.Id == id, cancellationToken);

        if (policy is null)
        {
            return NotFound();
        }

        database.Policies.Remove(policy);
        await database.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private async Task<IActionResult?> VerifyCustomerExistsAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClientFactory
                .CreateClient("CustomerService")
                .GetAsync($"api/customers/{customerId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid customer",
                    detail: $"Customer with ID {customerId} does not exist.");
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Customer Service returned status code {StatusCode} while verifying customer {CustomerId}.",
                    (int)response.StatusCode,
                    customerId);

                return CustomerServiceUnavailable();
            }

            return null;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Could not reach Customer Service to verify customer {CustomerId}.", customerId);
            return CustomerServiceUnavailable();
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "Customer Service timed out while verifying customer {CustomerId}.", customerId);
            return CustomerServiceUnavailable();
        }
    }

    private ObjectResult CustomerServiceUnavailable()
    {
        return Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Customer Service unavailable",
            detail: "The customer could not be verified because Customer Service is unavailable.");
    }
}
