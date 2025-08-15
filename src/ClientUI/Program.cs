using ClientUI;
using Messages;
using Shared;
using System.Diagnostics;
using System.Text.Json;

const string EndpointName = "ClientUI";

LoggingUtils.ConfigureLogging(EndpointName);

// Get the name of the current process
string currentProcessName = Process.GetCurrentProcess().ProcessName;

// Get all processes with that name
Process[] runningInstances = Process.GetProcessesByName(currentProcessName);

// The number of instances is the length of the array
int instanceCount = runningInstances.Length;

var instanceId = DeterministicGuid.Create(EndpointName, instanceCount++);
var instanceName = $"{EndpointName}  - {instanceId}";
Console.Title = instanceName;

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
    .UsingCustomIdentifier(instanceId)
    .UsingCustomDisplayName(instanceName);

var metrics = endpointConfiguration.EnableMetrics();
metrics.SendMetricDataToServiceControl(
    "Particular.Monitoring",
    TimeSpan.FromMilliseconds(500)
);

var routing = transport.Routing();
routing.RouteToEndpoint(typeof(PlaceOrder), "Sales");

var endpointInstance = await Endpoint.Start(endpointConfiguration);

var simulatedCustomers = new SimulatedCustomers(endpointInstance);
var cancellation = new CancellationTokenSource();
var simulatedWork = simulatedCustomers.Run(cancellation.Token);

RunUserInterfaceLoop(simulatedCustomers);

cancellation.Cancel();

await simulatedWork;

await endpointInstance.Stop();

void RunUserInterfaceLoop(SimulatedCustomers simulatedCustomers)
{
    while (true)
    {
        Console.Clear();
        Console.WriteLine("Simulating customers placing orders on a website");
        Console.WriteLine("Press [UP] to increase traffic");
        Console.WriteLine("Press [DOWN] to decrease traffic");
        Console.WriteLine("Press ESC to quit");
        Console.WriteLine();

        simulatedCustomers.WriteState(Console.Out);

        var input = Console.ReadKey(true);

        switch (input.Key)
        {
            case ConsoleKey.UpArrow:
                simulatedCustomers.IncreaseTraffic();
                break;
            case ConsoleKey.DownArrow:
                simulatedCustomers.DecreaseTraffic();
                break;
            case ConsoleKey.Escape:
                return;
        }
    }
}
