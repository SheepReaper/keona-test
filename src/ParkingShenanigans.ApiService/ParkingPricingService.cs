namespace ParkingShenanigans.ApiService;

public class ParkingPricingService(ParkingDb parking)
{
    public async Task<PricingResponse?> CalculatePrice(PricingRequest request, CancellationToken cancellationToken = default)
    {
        var parkingInfo = await parking.GetParkingInfo(request.PricingInfoId, cancellationToken);

        return parkingInfo is null ? null :new PricingResponse(CalculateTotalCost(parkingInfo, request.StartTime, request.EndTime));
    }

    private static double CalculateTotalCost(ParkingInfo parkingInfo, DateTime startTime, DateTime endTime)
    {
        var totalDuration = endTime - startTime;
        
        // Apply grace period - if total duration is within grace period, no cost
        // If duration exceeds grace period, charge for the entire duration
        if (totalDuration <= parkingInfo.GracePeriod)
        {
            return 0;
        }

        // Create time segments with their respective rates
        var timeSegments = CreateTimeSegments(parkingInfo, startTime, endTime);

        double totalCost = 0;

        foreach (var segment in timeSegments)
        {
            var duration = segment.EndTime - segment.StartTime;
            var hours = duration.TotalHours;
            totalCost += hours * segment.Rate;
        }

        return Math.Round(totalCost, 2);
    }

    private static List<PricingWindow> CreateTimeSegments(ParkingInfo parkingInfo, DateTime startTime, DateTime endTime)
    {
        var segments = new List<PricingWindow>();
        var currentTime = startTime;

        // Get all relevant pricing windows that overlap with the request period
        var relevantWindows = (parkingInfo.Windows ?? [])
          .Where(w => w.StartTime < endTime && w.EndTime > startTime)
          .OrderBy(w => w.StartTime)
          .ToList();

        while (currentTime < endTime)
        {
            // Find the next transition point (either a window start/end or the request end)
            var nextTransition = GetNextTransition(relevantWindows, currentTime, endTime);

            // Determine the rate for the current segment
            var rate = GetRateForTime(parkingInfo, relevantWindows, currentTime);

            segments.Add(new PricingWindow(currentTime, nextTransition, rate));
            currentTime = nextTransition;
        }

        return segments;
    }

    private static DateTime GetNextTransition(List<PricingWindow> windows, DateTime currentTime, DateTime endTime)
    {
        var transitions = new List<DateTime> { endTime };

        foreach (var window in windows)
        {
            if (window.StartTime > currentTime)
                transitions.Add(window.StartTime);
            if (window.EndTime > currentTime)
                transitions.Add(window.EndTime);
        }

        return transitions.Min();
    }

    private static double GetRateForTime(ParkingInfo parkingInfo, List<PricingWindow> windows, DateTime time)
    {
        // Check if time falls within any pricing window
        var applicableWindow = windows.FirstOrDefault(w => time >= w.StartTime && time < w.EndTime);

        return applicableWindow?.Rate ?? parkingInfo.DefaultHourlyRate;
    }
}
