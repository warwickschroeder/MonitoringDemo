using Messages;
using Microsoft.Extensions.DependencyInjection;
using Sales;
using Shared;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

const string EndpointName = "Sales";

LoggingUtils.ConfigureLogging(EndpointName);

// Get the name of the current process
string currentProcessName = Process.GetCurrentProcess().ProcessName;

// Get all processes with that name
Process[] runningInstances = Process.GetProcessesByName(currentProcessName);

// The number of instances is the length of the array
int instanceCount = runningInstances.Length;

var instanceId = DeterministicGuid.Create(EndpointName, instanceCount++);
var instanceName = $"{EndpointName} - {instanceId}";
Console.Title = instanceName;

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
endpointConfiguration.RegisterComponents(cc => cc.AddSingleton(simulationEffects));

var endpointInstance = await Endpoint.Start(endpointConfiguration);

RunUserInterfaceLoop(simulationEffects, instanceName);

await endpointInstance.Stop();

void RunUserInterfaceLoop(SimulationEffects state, string instanceName)
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine($"Sales Endpoint - {instanceName}");
        Console.WriteLine("Press F to process messages faster");
        Console.WriteLine("Press S to process messages slower");

        Console.WriteLine("Press ESC to quit");
        Console.WriteLine();

        state.WriteState(Console.Out);

        var input = Console.ReadKey(true);

        switch (input.Key)
        {
            case ConsoleKey.F:
                state.ProcessMessagesFaster();
                break;
            case ConsoleKey.S:
                state.ProcessMessagesSlower();
                break;
            case ConsoleKey.Escape:
                return;
        }
    }
}
