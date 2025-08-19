using Messages;
using Microsoft.Extensions.Logging;

namespace Shipping;

public class OrderBilledHandler(SimulationEffects simulationEffects, ILogger<OrderBilledHandler> logger) : IHandleMessages<OrderBilled>
{
    public async Task Handle(OrderBilled message, IMessageHandlerContext context)
    {
        logger.LogInformation("🟡 SHIPPING: Received OrderBilled event for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🟡 SHIPPING: Processing order billed notification for {message.OrderId}");

        await simulationEffects.SimulateOrderBilledMessageProcessing(context.CancellationToken);
        
        logger.LogInformation("🟡 SHIPPING: Completed processing OrderBilled event for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🟡 SHIPPING: Finished processing order billed for {message.OrderId}");
    }
}