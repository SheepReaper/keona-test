var builder = DistributedApplication.CreateBuilder(args);

var isIntegrationTest = args.Contains("--integration-test");

var mongo = builder.AddMongoDB("mongo")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithMongoExpress();

var mongoDbName = isIntegrationTest ? "parkingDbTest" : "parkingDb";

var appDb = mongo.AddDatabase(mongoDbName);

builder.AddProject<Projects.ParkingShenanigans_ApiService>("apiservice")
    .WithHttpHealthCheck("/health")
    .WithEnvironment("MongoDbName", mongoDbName)
    .WithReference(appDb)
    .WaitFor(appDb);

builder.Build().Run();
