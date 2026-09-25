using Microsoft.AspNetCore.OpenApi;
using MQTTnet;
using MQTTnet.Server;
using Ontly.Mes.Api;
using Ontly.Mes.Components;
using Ontly.Mes.Data;
using Ontly.Mes.Domain;
using Ontly.Mes.Realtime;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Embedded MQTT broker: one instance, shared by the publisher (server-side inject) and the
// interception hook that feeds the last-value store. An external MQTT client on the same
// network could publish to the same topics and would be handled identically.
builder.Services.AddSingleton(_ =>
{
    var options = new MqttServerOptionsBuilder().WithDefaultEndpoint().WithDefaultEndpointPort(1883).Build();
    return new MqttServerFactory().CreateMqttServer(options);
});
builder.Services.AddSingleton<TelemetryLastValueStore>();
builder.Services.AddSingleton<MqttTelemetryPublisher>();
builder.Services.AddHostedService<MqttBrokerHostedService>();

builder.Services.AddSingleton<InMemoryMesApplication>();
builder.Services.AddSingleton<IMesApplication>(sp => sp.GetRequiredService<InMemoryMesApplication>());
builder.Services.AddHostedService<SeedDataHostedService>();

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// The same converter that keeps MQTT payloads flat (Realtime/TelemetryJson.cs) applies here too,
// so a scalar like WorkCenterCode serializes as "CELL-01" over HTTP, not {"value":"CELL-01"}.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    foreach (var converter in TelemetryJson.Options.Converters) options.SerializerOptions.Converters.Add(converter);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// A generated domain type rejects invalid input in its constructor - including when that
// constructor runs during JSON model binding for an API request body. Turn that rejection into
// a clean 400 instead of an unhandled 500, without touching the Blazor error pipeline above.
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (ArgumentException exception) when (context.Request.Path.StartsWithSegments("/api"))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { error = exception.Message });
    }
});

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.MapOpenApi();
app.MapScalarApiReference(options => options.WithTitle("Ontly MES API"));
app.MapMesApi();

app.Run();

public partial class Program;
