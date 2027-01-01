namespace CloudManager.Host.Settings;

using CloudManager.Infrastructure.OracleCloud;

public sealed class OciSetting : IValidatableObject
{
    [Required]
    public string DefaultProfile { get; set; } = default!;

    public string? DefaultRegion { get; set; }

    // Defaults to the tenancy root when not specified
    public string? DefaultCompartmentId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!ProfileResolver.IsValidRegion(DefaultRegion))
        {
            yield return new ValidationResult("OCI default region is invalid.", [nameof(DefaultRegion)]);
        }
    }
}
