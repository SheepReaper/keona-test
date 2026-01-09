using System.ComponentModel.DataAnnotations;

namespace ParkingShenanigans.ApiService;

public record PricingWindow(DateTime StartTime, DateTime EndTime, [Range(0, double.MaxValue)] double Rate) : ITimeWindow;
