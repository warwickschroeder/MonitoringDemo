using Messages;
using Microsoft.Extensions.Logging;

namespace Billing;

public class OrderPlacedHandler(SimulationEffects simulationEffects, ILogger<OrderPlacedHandler> logger) : IHandleMessages<OrderPlaced>
{
    public async Task Handle(OrderPlaced message, IMessageHandlerContext context)
    {
        logger.LogInformation("🔵 BILLING: Received OrderPlaced message for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🔵 BILLING: Processing order {message.OrderId}");

        await simulationEffects.SimulatedMessageProcessing(context.CancellationToken);

        var orderBilled = new OrderBilled
        {
            OrderId = message.OrderId
        };

        logger.LogInformation("🔵 BILLING: Publishing OrderBilled event for OrderId: {OrderId}", orderBilled.OrderId);
        Console.WriteLine($"🔵 BILLING: Order {orderBilled.OrderId} has been billed");

        await context.Publish(orderBilled);
        
        logger.LogInformation("🔵 BILLING: Successfully published OrderBilled event for OrderId: {OrderId}", orderBilled.OrderId);
    }
}