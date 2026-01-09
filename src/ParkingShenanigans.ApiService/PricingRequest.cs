namespace ParkingShenanigans.ApiService;

public record PricingRequest(string PricingInfoId, DateTime StartTime, DateTime EndTime) : ITimeWindow;
