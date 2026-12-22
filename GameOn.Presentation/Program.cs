// <copyright file="Program.cs" company="LeadOn's Corp'">
// Copyright (c) LeadOn's Corp'. All rights reserved.
// </copyright>

using System.Text.Json.Serialization.Metadata;
using GameOn.Application;
using GameOn.Application.Common.Players.Services;
using GameOn.Common.Exceptions;
using GameOn.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Adding all layers
builder.Services.AddPersistence();
builder.Services.AddApplication();

// A background job that fails must not take the API down with it (the default, StopHost, would): each job
// already catches and logs the error of its own ticks, so this is only the safety net for one that forgets.
// The failed job stops and the host logs its exception.
builder.Services.Configure<HostOptions>(o => o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.Ignore);

// Setting up ASP.NET
builder.Services.AddControllers();

// A player's Keycloak ID only goes to admins and its real name only to signed-in users, on every route that
// writes a Player or a PlayerDto (see PlayerIdentityJson).
builder.Services.AddHttpContextAccessor();
builder.Services.AddOptions<JsonOptions>().Configure<IHttpContextAccessor>((options, accessor) =>
    options.JsonSerializerOptions.TypeInfoResolver = (options.JsonSerializerOptions.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver())
        .WithAddedModifier(PlayerIdentityJson.HideIdentity(() => accessor.HttpContext?.User)));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.EnableAnnotations();
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "8.16.0",
        Title = "LeadOn's Corp - GameOn! API",
        Description = "This API goal is to monitor players performance across multiple games.",
        Contact = new OpenApiContact
        {
            Email = "virot.valentin@gmail.com",
            Name = "Valentin Virot",
        },
    });
});

// Setting CORS policy
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    policy.AllowAnyHeader().AllowAnyOrigin().AllowAnyMethod();
}));

// Adding authentication
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(o =>
{
    o.Authority = Environment.GetEnvironmentVariable("JWT_AUTHORITY") ?? throw new MissingEnvironmentVariableException("JWT_AUTHORITY");
    o.Audience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? throw new MissingEnvironmentVariableException("JWT_AUDIENCE");
    o.RequireHttpsMetadata = false;

    // No custom response on a failed authentication: an invalid or expired token leaves the request anonymous, a
    // public route answers as usual and an [Authorize] one gets the standard 401, whose WWW-Authenticate header
    // tells why. Writing a 401 from OnAuthenticationFailed started the response while the request went on, so the
    // action (or the challenge) then threw on a response already sent.
});

var app = builder.Build();

// Configuring SwaggerGen
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
});

// Using CORS
app.UseCors();

// Configuring authentication
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
