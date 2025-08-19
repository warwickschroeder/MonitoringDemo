using ClientUI;
using Messages;
using Microsoft.AspNetCore.SignalR;
using Shared;
using System.Diagnostics;
using System.Text.Json;

const string EndpointName = "ClientUI";

// Get the name of the current process
string currentProcessName = Process.GetCurrentProcess().ProcessName;
Process[] runningInstances = Process.GetProcessesByName(currentProcessName);
int instanceCount = runningInstances.Length;
var instanceId = DeterministicGuid.Create(EndpointName, instanceCount++);
var instanceName = $"{EndpointName} - {instanceId}";
Console.Title = instanceName;

// Configure NServiceBus endpoint
var endpointConfiguration = new EndpointConfiguration(EndpointName);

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

var routing = transport.Routing();
routing.RouteToEndpoint(typeof(PlaceOrder), "Sales");

// Set up the web application
var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on a specific port
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5053); // ClientUI service SignalR port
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

// Add NServiceBus
builder.UseNServiceBus(endpointConfiguration);

// Register SimulatedCustomers as a factory since it needs IMessageSession
builder.Services.AddSingleton<SimulatedCustomers>(provider => 
{
    var messageSession = provider.GetRequiredService<IMessageSession>();
    var logger = provider.GetRequiredService<ILogger<SimulatedCustomers>>();
    return new SimulatedCustomers(messageSession, logger);
});

// Build the application
var app = builder.Build();

// Configure the HTTP request pipeline
app.UseCors("AllowMonitoringUI");
app.UseRouting();

app.MapHub<ClientUIHub>("/clientuihub");

// Start the application
await app.StartAsync();

// Get the required services from the host
var messageSession = app.Services.GetRequiredService<IMessageSession>();
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var hubContext = app.Services.GetRequiredService<IHubContext<ClientUIHub>>();
var ct = app.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;

// Get SimulatedCustomers instance from DI
var simulatedCustomers = app.Services.GetRequiredService<SimulatedCustomers>();

// Redirect console output to SignalR
var originalConsoleOut = Console.Out;
var signalRWriter = new SignalRConsoleWriter(originalConsoleOut, hubContext);
Console.SetOut(signalRWriter);

Console.WriteLine("========================================");
Console.WriteLine($"ClientUI Endpoint - {instanceId}");
Console.WriteLine("========================================");
Console.WriteLine("SignalR Hub available at: http://localhost:5053/clientuihub");
Console.WriteLine("Connect via Monitoring UI at: http://localhost:5000");
Console.WriteLine("----------------------------------------");
Console.WriteLine("Console Controls:");
Console.WriteLine("  Press UP to increase traffic");
Console.WriteLine("  Press DOWN to decrease traffic");
Console.WriteLine("  Press [CTRL+C] to exit");
Console.WriteLine("========================================");

// Send initial state
using (var writer = new StringWriter())
{
    simulatedCustomers.WriteState(writer);
    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
}

// Start simulated customers
var cancellation = new CancellationTokenSource();
var simulatedWork = simulatedCustomers.Run(cancellation.Token);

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
            case ConsoleKey.UpArrow:
                simulatedCustomers.IncreaseTraffic();
                simulatedCustomers.WriteState(Console.Out);
                using (var writer = new StringWriter())
                {
                    simulatedCustomers.WriteState(writer);
                    await hubContext.Clients.All.SendAsync("StateUpdate", writer.ToString());
                }
                break;
            case ConsoleKey.DownArrow:
                simulatedCustomers.DecreaseTraffic();
                simulatedCustomers.WriteState(Console.Out);
                using (var writer = new StringWriter())
                {
                    simulatedCustomers.WriteState(writer);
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

// Stop simulated customers
cancellation.Cancel();
await simulatedWork;

// Restore original console output
Console.SetOut(originalConsoleOut);

await app.StopAsync();