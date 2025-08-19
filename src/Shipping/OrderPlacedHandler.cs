using Messages;
using Microsoft.Extensions.Logging;

namespace Shipping;

public class OrderPlacedHandler(SimulationEffects simulationEffects, ILogger<OrderPlacedHandler> logger) : IHandleMessages<OrderPlaced>
{
    public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
    {
        logger.LogInformation("🟡 SHIPPING: Received OrderPlaced event for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🟡 SHIPPING: Processing order placed notification for {message.OrderId}");

        await simulationEffects.SimulateOrderPlacedMessageProcessing(context.CancellationToken);
        
        logger.LogInformation("🟡 SHIPPING: Completed processing OrderPlaced event for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🟡 SHIPPING: Finished processing order placed for {message.OrderId}");
    }
}