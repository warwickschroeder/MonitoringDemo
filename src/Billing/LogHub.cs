using Microsoft.AspNetCore.SignalR;

namespace Billing;

public class LogHub(SimulationEffects simulationEffects) : Hub
{
    private readonly SimulationEffects _simulationEffects = simulationEffects ?? throw new ArgumentNullException(nameof(simulationEffects));

    public void IncreaseFailureRate()
    {
        _simulationEffects.IncreaseFailureRate();
        _simulationEffects.WriteState(Console.Out);
        SendStateUpdateSync();
    }

    public void DecreaseFailureRate()
    {
        _simulationEffects.DecreaseFailureRate();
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