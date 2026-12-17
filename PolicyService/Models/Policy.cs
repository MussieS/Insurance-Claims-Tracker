using System.ComponentModel.DataAnnotations;

namespace PolicyService.Models;

public class Policy : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int CustomerId { get; set; }

    [Required]
    [StringLength(50)]
    public string PolicyType { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal Premium { get; set; }

    [Range(typeof(decimal), "0", "1000000000")]
    public decimal Deductible { get; set; }

    [Range(typeof(decimal), "0.01", "1000000000")]
    public decimal CoverageLimit { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate == default)
        {
            yield return new ValidationResult(
                "Start date is required.",
                [nameof(StartDate)]);
        }

        if (EndDate == default)
        {
            yield return new ValidationResult(
                "End date is required.",
                [nameof(EndDate)]);
        }

        if (StartDate != default && EndDate != default && EndDate <= StartDate)
        {
            yield return new ValidationResult(
                "End date must be after the start date.",
                [nameof(EndDate)]);
        }
    }
}
