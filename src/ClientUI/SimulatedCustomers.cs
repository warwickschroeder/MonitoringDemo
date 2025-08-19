using Messages;
using Microsoft.Extensions.Logging;

namespace ClientUI;

public class SimulatedCustomers(IMessageSession messageSession, ILogger<SimulatedCustomers>? logger = null)
{
    public void WriteState(TextWriter output)
    {
        output.WriteLine($"Sending {rate} orders / second");
    } 

       public void IncreaseTraffic()
        {
            rate += 1;
        }

        public void DecreaseTraffic()
        {
            rate = rate != 0 ? rate -= 1 : 0;
        } 

    public async Task Run(CancellationToken cancellationToken = default)
    {
        nextReset = DateTime.UtcNow.AddSeconds(1);
        currentIntervalCount = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            var now = DateTime.UtcNow;
            if (now > nextReset)
            {
                currentIntervalCount = 0;
                nextReset = now.AddSeconds(1);
            }

            await PlaceSingleOrder(cancellationToken);
            currentIntervalCount++;

            try
            {
                if (currentIntervalCount >= rate)
                {
                    var delay = nextReset - DateTime.UtcNow;
                    if (delay > TimeSpan.Zero)
                    {
                        await Task.Delay(delay, cancellationToken);
                    }
                }
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }
    }

    async Task PlaceSingleOrder(CancellationToken cancellationToken)
    {
        var placeOrderCommand = new PlaceOrder
        {
            OrderId = Guid.NewGuid().ToString()
        };

        logger?.LogInformation("🟠 CLIENTUI: Sending PlaceOrder command for OrderId: {OrderId}", placeOrderCommand.OrderId);
        Console.WriteLine($"🟠 CLIENTUI: Customer placing order {placeOrderCommand.OrderId}");

        await messageSession.Send(placeOrderCommand, cancellationToken);
        
        logger?.LogInformation("🟠 CLIENTUI: Successfully sent PlaceOrder command for OrderId: {OrderId}", placeOrderCommand.OrderId);
    }

    DateTime nextReset;
    int currentIntervalCount;
    int rate = 1;
}