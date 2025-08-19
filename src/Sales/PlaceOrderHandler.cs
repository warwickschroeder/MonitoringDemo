using Messages;
using Microsoft.Extensions.Logging;

namespace Sales;

public class PlaceOrderHandler(SimulationEffects simulationEffects, ILogger<PlaceOrderHandler> logger) : IHandleMessages<PlaceOrder>
{
    public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
    {
        logger.LogInformation("🟢 SALES: Received PlaceOrder command for OrderId: {OrderId}", message.OrderId);
        Console.WriteLine($"🟢 SALES: Processing order placement for {message.OrderId}");

        // Simulate the time taken to process a message
        await simulationEffects.SimulateMessageProcessing(context.CancellationToken);

        var orderPlaced = new OrderPlaced
        {
            OrderId = message.OrderId
        };

        logger.LogInformation("🟢 SALES: Publishing OrderPlaced event for OrderId: {OrderId}", orderPlaced.OrderId);
        Console.WriteLine($"🟢 SALES: Order {orderPlaced.OrderId} has been placed");

        await context.Publish(orderPlaced);
        
        logger.LogInformation("🟢 SALES: Successfully published OrderPlaced event for OrderId: {OrderId}", orderPlaced.OrderId);
    }
}