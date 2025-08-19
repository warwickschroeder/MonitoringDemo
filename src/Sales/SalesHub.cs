using Microsoft.AspNetCore.SignalR;

namespace Sales;

public class SalesHub : Hub
{
    private readonly SimulationEffects _simulationEffects;

    public SalesHub(SimulationEffects simulationEffects)
    {
        _simulationEffects = simulationEffects ?? throw new ArgumentNullException(nameof(simulationEffects));
    }

    public void ProcessMessagesFaster()
    {
        _simulationEffects.ProcessMessagesFaster();
        _simulationEffects.WriteState(Console.Out);
        SendStateUpdateSync();
    }

    public void ProcessMessagesSlower()
    {
        _simulationEffects.ProcessMessagesSlower();
        _simulationEffects.WriteState(Console.Out);
        SendStateUpdateSync();
    }

    public void GetCurrentState()
    {
        SendStateUpdateSync();
    }

    private void SendStateUpdateSync()
    {
        using var writer = new StringWriter();
        _simulationEffects.WriteState(writer);
        var state = writer.ToString();
        
        // Capture the clients reference before the async operation
        var clients = Clients.All;
        
        // Use fire-and-forget for the async call
        _ = Task.Run(async () =>
        {
            try
            {
                await clients.SendAsync("StateUpdate", state);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"SignalR SendAsync error: {ex.Message}");
            }
        });
    }
}