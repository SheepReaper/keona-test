using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace ParkingShenanigans.ApiService;

public record ParkingInfo(
    string Id, 
    [Range(0, double.MaxValue)]
    double DefaultHourlyRate, 
    [DefaultValue(typeof(TimeSpan), "00:00:00")] 
    TimeSpan? GracePeriod = null, 
    PricingWindow[]? Windows = null) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var _windows = Windows ?? [];

        // First check that each individual window is valid
        foreach (var result in _windows.SelectMany(w => ((ITimeWindow)w).Validate(validationContext)))
        {
            yield return result;
        }

        // Validate that there are no overlapping pricing windows
        for (int i = 0; i < _windows.Length; i++)
        {
            for (int j = i + 1; j < _windows.Length; j++)
            {
                var window1 = _windows[i];
                var window2 = _windows[j];

                // Check if windows overlap: window1.Start < window2.End && window2.Start < window1.End
                if (window1.StartTime < window2.EndTime && window2.StartTime < window1.EndTime)
                {
                    yield return new ValidationResult(
                        $"Pricing windows overlap: [{window1.StartTime:yyyy-MM-dd HH:mm:ss} - {window1.EndTime:yyyy-MM-dd HH:mm:ss}] and [{window2.StartTime:yyyy-MM-dd HH:mm:ss} - {window2.EndTime:yyyy-MM-dd HH:mm:ss}]",
                        [nameof(Windows)]);
                }
            }
        }
    }
}