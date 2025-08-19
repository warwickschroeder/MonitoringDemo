using Microsoft.AspNetCore.SignalR;

namespace ClientUI;

public class ClientUIHub : Hub
{
    private readonly SimulatedCustomers _simulatedCustomers;

    public ClientUIHub(SimulatedCustomers simulatedCustomers)
    {
        _simulatedCustomers = simulatedCustomers ?? throw new ArgumentNullException(nameof(simulatedCustomers));
    }

    public void IncreaseTraffic()
    {
        _simulatedCustomers.IncreaseTraffic();
        _simulatedCustomers.WriteState(Console.Out);
        SendStateUpdateSync();
    }

    public void DecreaseTraffic()
    {
        _simulatedCustomers.DecreaseTraffic();
        _simulatedCustomers.WriteState(Console.Out);
        SendStateUpdateSync();
    }

    public void GetCurrentState()
    {
        SendStateUpdateSync();
    }

    private void SendStateUpdateSync()
    {
        using var writer = new StringWriter();
        _simulatedCustomers.WriteState(writer);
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