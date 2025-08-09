using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var db = postgres.AddDatabase("postgresdb");

var cache = builder.AddRedis("cache");

builder.AddProject<Projects.Server>("server")
       .WithReference(db)
       .WithReference(cache);

builder.Build().Run();
