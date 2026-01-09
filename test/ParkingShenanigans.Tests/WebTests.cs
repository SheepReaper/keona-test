using System.Net.Http.Json;

using MongoDB.Driver;

using ParkingShenanigans.ApiService;

namespace ParkingShenanigans.Tests;

public sealed class WebTests(ParkingInfoFixture fixture) : ApiTestBase(fixture), IClassFixture<ParkingInfoFixture>
{
    [Fact]
    public async Task GetApiResourceRootReturnsOkStatusCode()
    {
        // Arrange
        Assert.NotNull(ApiClient);

        // Act
        var response = await ApiClient.GetAsync("/", TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SimpleSingleDayPricing()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await fixture.SetParkingInfoAsync(
            new ParkingInfo(
                "LOT001",
                10.0,
                TimeSpan.FromMinutes(0), // No grace period
                [
                    new PricingWindow(new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 18, 0, 0, DateTimeKind.Utc), 15.0),
                    new PricingWindow(new DateTime(2026, 1, 5, 18, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 22, 0, 0, DateTimeKind.Utc), 12.0),
                ]
            ), cancellationToken
        );

        // Act
        var response = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT001",
            new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 5, 20, 0, 0, DateTimeKind.Utc)), cancellationToken);

        var data = await response.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(data);
        Assert.Equal(184.0, data.TotalCost);
    }

    [Fact]
    public async Task ComplexMultiDayPricing()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        // Set up complex multi-day pricing scenario with non-contiguous windows
        await fixture.SetParkingInfoAsync(
            new ParkingInfo(
                "LOT002",
                10.0, // Default $10/hour
                TimeSpan.FromMinutes(0), // No grace period
                [
                    // Day 1 (Jan 5): Morning rush hour
                    new PricingWindow(new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 10, 0, 0, DateTimeKind.Utc), 20.0),
                    // Day 1 (Jan 5): Evening rush hour  
                    new PricingWindow(new DateTime(2026, 1, 5, 17, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 19, 0, 0, DateTimeKind.Utc), 15.0),
                    // Day 3 (Jan 7): All-day event pricing (skip Day 2 entirely)
                    new PricingWindow(new DateTime(2026, 1, 7, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 7, 18, 0, 0, DateTimeKind.Utc), 25.0),
                    // Day 4 (Jan 8): Weekend discount pricing
                    new PricingWindow(new DateTime(2026, 1, 8, 12, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 8, 20, 0, 0, DateTimeKind.Utc), 8.0),
                ]
            ), cancellationToken
        );

        // Act: Multi-day parking session from Jan 5 7:00 AM to Jan 8 9:00 PM (4 days, 2 hours)
        var response = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT002",
            new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc),   // Sunday 7 AM
            new DateTime(2026, 1, 8, 21, 0, 0, DateTimeKind.Utc)), // Wednesday 9 PM
            cancellationToken);

        var data = await response.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(data);

        // Manual calculation:
        // Day 1 (Jan 5): 7-8 AM (1h @ $10) + 8-10 AM (2h @ $20) + 10-17 (7h @ $10) + 17-19 (2h @ $15) + 19-24 (5h @ $10) = 10 + 40 + 70 + 30 + 50 = 200
        // Day 2 (Jan 6): 24h @ $10 = 240  
        // Day 3 (Jan 7): 0-9 AM (9h @ $10) + 9-18 (9h @ $25) + 18-24 (6h @ $10) = 90 + 225 + 60 = 375
        // Day 4 (Jan 8): 0-12 (12h @ $10) + 12-20 (8h @ $8) + 20-21 (1h @ $10) = 120 + 64 + 10 = 194
        // Total: 200 + 240 + 375 + 194 = 1009
        Assert.Equal(1009.0, data.TotalCost);
    }

    [Fact]
    public async Task GracePeriodPricing()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await fixture.SetParkingInfoAsync(
            new ParkingInfo(
                "LOT003",
                10.0, // Default $10/hour
                TimeSpan.FromMinutes(30), // 30 minute grace period
                [
                    new PricingWindow(new DateTime(2026, 1, 5, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 17, 0, 0, DateTimeKind.Utc), 20.0),
                ]
            ), cancellationToken
        );

        // Test Case 1: Within grace period (20 minutes) - should be free
        var response1 = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT003",
            new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 5, 8, 20, 0, DateTimeKind.Utc)), cancellationToken);

        var data1 = await response1.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response1.StatusCode);
        Assert.NotNull(data1);
        Assert.Equal(0.0, data1.TotalCost);

        // Test Case 2: Exactly at grace period limit (30 minutes) - should be free
        var response2 = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT003",
            new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 5, 8, 30, 0, DateTimeKind.Utc)), cancellationToken);

        var data2 = await response2.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response2.StatusCode);
        Assert.NotNull(data2);
        Assert.Equal(0.0, data2.TotalCost);

        // Test Case 3: Exceeds grace period (45 minutes) - should charge for full duration
        var response3 = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT003",
            new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 5, 8, 45, 0, DateTimeKind.Utc)), cancellationToken);

        var data3 = await response3.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response3.StatusCode);
        Assert.NotNull(data3);
        // 45 minutes (0.75 hours) at default rate of $10/hour = $7.50
        Assert.Equal(7.5, data3.TotalCost);

        // Test Case 4: Grace period exceeded with special pricing window (2 hours total)
        // 8:00-9:00 (1h @ $10) + 9:00-10:00 (1h @ $20) = 10 + 20 = 30
        var response4 = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT003",
            new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 5, 10, 0, 0, DateTimeKind.Utc)), cancellationToken);

        var data4 = await response4.Content.ReadFromJsonAsync<PricingResponse>(cancellationToken: cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response4.StatusCode);
        Assert.NotNull(data4);
        Assert.Equal(30.0, data4.TotalCost);
    }

    [Fact]
    public async Task CreateParkingInfo()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var newParkingInfo = new ParkingInfo(
            "LOT004",
            12.0,
            TimeSpan.FromMinutes(15),
            [
                new PricingWindow(new DateTime(2026, 1, 10, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 10, 17, 0, 0, DateTimeKind.Utc), 18.0),
            ]
        );

        var serialized = System.Text.Json.JsonSerializer.Serialize(newParkingInfo);

        // Act
        var response = await ApiClient.PostAsJsonAsync("/parking-info", newParkingInfo, cancellationToken);

        var verify = await fixture.ParkingInfos.FindAsync(pi => pi.Id == "LOT004", cancellationToken: cancellationToken);
        var createdParkingInfo = await verify.FirstOrDefaultAsync(cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(createdParkingInfo);
        Assert.Equal(newParkingInfo.Id, createdParkingInfo.Id);
        Assert.Equal($"/parking-info/{newParkingInfo.Id}", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task UpdateParkingInfo()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        var initialParkingInfo = await fixture.SetParkingInfoAsync(new ParkingInfo(
            "LOT005",
            10.0,
            TimeSpan.FromMinutes(10),
            [
                new PricingWindow(new DateTime(2026, 1, 11, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 11, 17, 0, 0, DateTimeKind.Utc), 15.0),
            ]), cancellationToken
        );

        // Updated parking info with different rates and grace period
        var updatedParkingInfo = new ParkingInfo(
            "LOT005",
            20.0, // Changed default rate
            TimeSpan.FromMinutes(30), // Changed grace period
            [
                new PricingWindow(new DateTime(2026, 1, 11, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 11, 18, 0, 0, DateTimeKind.Utc), 25.0), // Different window
            ]
        );

        // Act
        var response = await ApiClient.PutAsJsonAsync("/parking-info", updatedParkingInfo, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var responseContent = await response.Content.ReadFromJsonAsync<ParkingInfo>(cancellationToken: cancellationToken);
        Assert.NotNull(responseContent);
        Assert.Equal(updatedParkingInfo.Id, responseContent.Id);
        Assert.Equal(updatedParkingInfo.DefaultHourlyRate, responseContent.DefaultHourlyRate);
        Assert.Equal(updatedParkingInfo.GracePeriod, responseContent.GracePeriod);
        Assert.Equal(updatedParkingInfo.Windows?.Length, responseContent.Windows?.Length);

        // Test mismatched ID returns NotFound
        var mismatchedParkingInfo = new ParkingInfo(
            "LOT999",
            5.0,
            TimeSpan.FromMinutes(5),
            []
        );

        var notFound = await ApiClient.PutAsJsonAsync("/parking-info", mismatchedParkingInfo, cancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
    }

    [Fact]
    public async Task PricingRequestValidationRejectsInvalidTimeRange()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;

        await fixture.SetParkingInfoAsync(
            new ParkingInfo(
                "LOT999",
                10.0,
                TimeSpan.FromMinutes(0),
                [
                    new PricingWindow(new DateTime(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 5, 18, 0, 0, DateTimeKind.Utc), 15.0),
                ]
            ), cancellationToken
        );

        // Act - Send invalid request where EndTime is before StartTime
        var response = await ApiClient.PostAsJsonAsync("/pricing", new PricingRequest(
            "LOT999",
            new DateTime(2026, 1, 5, 20, 0, 0, DateTimeKind.Utc), // EndTime
            new DateTime(2026, 1, 5, 7, 0, 0, DateTimeKind.Utc)), // StartTime - this is backwards!
            cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var errorResponse = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.Contains("StartTime must be earlier than EndTime", errorResponse);
    }

    [Fact]
    public async Task ParkingInfoValidationRejectsOverlappingWindows()
    {
        // Arrange
        var cancellationToken = TestContext.Current.CancellationToken;
        var overlappingParkingInfo = new ParkingInfo(
            "INVALID_LOT",
            15.0,
            TimeSpan.FromMinutes(20),
            [
                // Overlapping windows: first ends at 12:00, second starts at 11:30
                new PricingWindow(new DateTime(2026, 1, 13, 9, 0, 0, DateTimeKind.Utc), new DateTime(2026, 1, 13, 12, 0, 0, DateTimeKind.Utc), 20.0),
                new PricingWindow(new DateTime(2026, 1, 13, 11, 30, 0, DateTimeKind.Utc), new DateTime(2026, 1, 13, 14, 0, 0, DateTimeKind.Utc), 18.0),
            ]
        );

        // Act - POST endpoint should reject overlapping windows
        var postResponse = await ApiClient.PostAsJsonAsync("/parking-info", overlappingParkingInfo, cancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, postResponse.StatusCode);
        
        var postErrorResponse = await postResponse.Content.ReadAsStringAsync(cancellationToken);
        Assert.Contains("Pricing windows overlap", postErrorResponse);

        // Test PUT endpoint also rejects overlapping windows
        var putResponse = await ApiClient.PutAsJsonAsync("/parking-info", overlappingParkingInfo, cancellationToken);
        
        Assert.Equal(HttpStatusCode.BadRequest, putResponse.StatusCode);
        
        var putErrorResponse = await putResponse.Content.ReadAsStringAsync(cancellationToken);
        Assert.Contains("Pricing windows overlap", putErrorResponse);
    }
}
