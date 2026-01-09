using Microsoft.AspNetCore.Mvc;

using MongoDB.Driver.Core.Extensions.DiagnosticSources;

using ParkingShenanigans.ApiService;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add service defaults & Aspire client integrations.
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddSingleton<ParkingPricingService>();

builder.AddMongoDBClient(
    builder.Configuration["MongoDbName"] ?? "parkingDb",
    null,
    settings => settings.ClusterConfigurator = c => c.Subscribe(
        new DiagnosticsActivityEventSubscriber(
            new InstrumentationOptions()
            {
                CaptureCommandText = true
            }
        )
));

builder.Services.AddSingleton<ParkingDb>();

builder.Services.AddValidation();

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.DefaultOpenAllTags = true);
}

app
    .MapGet("/", () => Results.Ok("ParkingShenanigans ApiService is running."))
    .Produces<string>()
    .WithTags("Health")
    .WithDescription("Health check endpoint.");

app
    .MapPost("/pricing", async ([FromBody] PricingRequest req, [FromServices] ParkingPricingService pricing, CancellationToken cancellationToken) =>
    {
        var response = await pricing.CalculatePrice(req, cancellationToken);

        return response is null ? Results.NotFound() : Results.Ok(response);
    })
    .Produces<PricingResponse>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesValidationProblem()
    .WithTags("Pricing")
    .WithDescription("Calculate parking price based on the provided pricing request.");

app
    .MapGet("/parking-info/{id}", async (string id, [FromServices] ParkingDb parkingDb, CancellationToken cancellationToken) =>
    {
        var parkingInfo = await parkingDb.GetParkingInfo(id, cancellationToken);

        return parkingInfo is null ? Results.NotFound() : Results.Ok(parkingInfo);
    })
    .Produces<ParkingInfo>()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .WithTags("ParkingInfo")
    .WithDescription("Retrieve parking information by its identifier.");

app
    .MapPost("/parking-info", async ([FromBody] ParkingInfo parkingInfo, [FromServices] ParkingDb parkingDb, CancellationToken cancellationToken) =>
    {
        var result = await parkingDb.CreateParkingInfo(parkingInfo, cancellationToken);

        return result is null ? Results.Conflict() : Results.Created($"/parking-info/{result.Id}", result);
    })
    .Produces<ParkingInfo>(StatusCodes.Status201Created)
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status409Conflict)
    .WithTags("ParkingInfo")
    .WithDescription("Add new parking information.");

app
    .MapPut("/parking-info", async ([FromBody] ParkingInfo parkingInfo, [FromServices] ParkingDb parkingDb, CancellationToken cancellationToken) =>
    {
        var result = await parkingDb.UpdateParkingInfo(parkingInfo, cancellationToken);

        return result is null ? Results.NotFound() : Results.Ok(result);
    })
    .Produces<ParkingInfo>()
    .ProducesValidationProblem()
    .ProducesProblem(StatusCodes.Status404NotFound)
    .WithTags("ParkingInfo")
    .WithDescription("Update existing parking information.");

app.MapDefaultEndpoints();

app.Run();
