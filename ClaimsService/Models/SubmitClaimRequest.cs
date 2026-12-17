using System.ComponentModel.DataAnnotations;

namespace ClaimsService.Models;

/// <summary>Information required to submit a claim.</summary>
public sealed class SubmitClaimRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int PolicyId { get; init; }

    public DateOnly LossDate { get; init; }

    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal LossAmount { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (LossDate == default)
        {
            yield return new ValidationResult(
                "Loss date is required.",
                [nameof(LossDate)]);
        }
    }
}
