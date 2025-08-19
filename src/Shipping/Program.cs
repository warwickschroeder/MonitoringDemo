using Messages;
using Microsoft.AspNetCore.SignalR;
using Shipping;
using Shared;
using System.Diagnostics;
using System.Text.Json;

const string EndpointName = "Shipping";

// Get the name of the current process
string currentProcessName = Process.GetCurrentProcess().ProcessName;
Process[] runningInstances = Process.GetProcessesByName(currentProcessName);
int instanceCount = runningInstances.Length;
var instanceId = DeterministicGuid.Create(EndpointName, instanceCount++);
var instanceName = $"{EndpointName} - {instanceId}";
Console.Title = instanceName;

// Configure NServiceBus endpoint
var endpointConfiguration = new EndpointConfiguration(EndpointName);
endpointConfiguration.LimitMessageProcessingConcurrencyTo(4);

var serializer = endpointConfiguration.UseSerialization<SystemJsonSerializer>();
serializer.Options(new JsonSerializerOptions
{
    TypeInfoResolverChain =
        {
            MessagesSerializationContext.Default
        }
});

var transport = endpointConfiguration.UseTransport<RabbitMQTransport>();
transport.UseConventionalRoutingTopology(QueueType.Quorum);
transport.ConnectionString("host=10.0.10.230");
endpointConfiguration.EnableInstallers();

endpointConfiguration.AuditProcessedMessagesTo("audit");
endpointConfiguration.SendHeartbeatTo("Particular.ServiceControl");

endpointConfiguration.UniquelyIdentifyRunningInstance()
    .UsingCustomDisplayName(instanceName)
    .UsingCustomIdentifier(instanceId);

var metrics = endpointConfiguration.EnableMetrics();
metrics.SendMetricDataToServiceControl(
    "Particular.Monitoring",
    TimeSpan.FromMilliseconds(500)
);

var simulationEffects = new SimulationEffects();

// Set up the web application
var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on a specific port
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5052); // Shipping service SignalR port
});

// Add services
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMonitoringUI",
        builder => builder
            .WithOrigins("http://localhost:5000")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});
builder.Services.AddSignalR();
builder.Services.AddSingleton(simulationEffects);

// Register SimulationEffects with NServiceBus container (needed for handlers)
endpointConfiguration.RegisterComponents(cc => cc.AddSingleton(simulationEffects));

// Add NServiceBus
builder.UseNServiceBus(endpointConfiguration);

// Build the application
var app = builder.Build();

// Configure the HTTP request pipeline
app.UseCors("AllowMonitoringUI");
app.UseRouting();

app.MapHub<ShippingHub>("/shippinghub");

// Start the application
await app.StartAsync();

// Get the required services from the host
var messageSession = app.Services.GetRequiredService<IMessageSession>();
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var hubContext = app.Services.GetRequiredService<IHubContext<ShippingHub>>();
var ct = app.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

// Redirect console output to SignalR
var originalConsoleOut = Console.Out;
var signalRWriter = new SignalRConsoleWriter(originalConsoleOut, hubContext);
Console.SetOut(signalRWriter);

Console.WriteLine("========================================");
Console.WriteLine($"Shipping Endpoint - {instanceId}");
Console.WriteLine("========================================");
Console.WriteLine("SignalR Hub available at: http://localhost:5052/shippinghub");
Console.WriteLine("Connect via Monitoring UI at: http://localhost:5000");
Console.WriteLine("----------------------------------------");
Console.WriteLine("Console Controls:");
Console.WriteLine("  Press D to toggle resource degradation simulation");
Console.WriteLine("  Press F to process OrderBilled events faster");
Console.WriteLine("  Press S to process OrderBilled events slower");
Console.WriteLine("  Press [CTRL+C] to exit");
Console.WriteLine("========================================");

// Send initial state
using (var writer = new StringWriter())
{
    simulationEffects.WriteState(writer);
    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
}

// Handle console input
var consoleTask = Task.Run(async () =>
{
    while (!ct.IsCancellationRequested)
    {
        if (!Console.KeyAvailable)
        {
            // Wait a short time before checking again
            await Task.Delay(100, CancellationToken.None);
            continue;
        }

        var input = Console.ReadKey(true);

        switch (input.Key)
        {
            case ConsoleKey.D:
                simulationEffects.ToggleDegradationSimulation();
                simulationEffects.WriteState(Console.Out);
                using (var writer = new StringWriter())
                {
                    simulationEffects.WriteState(writer);
                    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
                }
                break;
            case ConsoleKey.F:
                simulationEffects.ProcessMessagesFaster();
                simulationEffects.WriteState(Console.Out);
                using (var writer = new StringWriter())
                {
                    simulationEffects.WriteState(writer);
                    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
                }
                break;
            case ConsoleKey.S:
                simulationEffects.ProcessMessagesSlower();
                simulationEffects.WriteState(Console.Out);
                using (var writer = new StringWriter())
                {
                    simulationEffects.WriteState(writer);
                    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
                }
                break;
            case ConsoleKey.Escape:
                Environment.Exit(0);
                break;
        }
    }
});

// Wait for shutdown
await app.WaitForShutdownAsync();

// Restore original console output
Console.SetOut(originalConsoleOut);

await app.StopAsync();