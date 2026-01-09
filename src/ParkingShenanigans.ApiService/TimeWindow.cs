using System.ComponentModel.DataAnnotations;

namespace ParkingShenanigans.ApiService;

public interface ITimeWindow: IValidatableObject
{
    DateTime StartTime { get; }
    DateTime EndTime { get; }
    IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
    {
        if (StartTime >= EndTime)
        {
            yield return new ValidationResult(
                "StartTime must be earlier than EndTime.",
                [nameof(StartTime), nameof(EndTime)]);
        }
    }
}
