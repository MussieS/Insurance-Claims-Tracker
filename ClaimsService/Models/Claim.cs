using System.ComponentModel.DataAnnotations;

namespace ClaimsService.Models;

public class Claim : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int PolicyId { get; set; }

    public DateOnly LossDate { get; set; }

    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal LossAmount { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal ClaimPayment { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.Pending;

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
