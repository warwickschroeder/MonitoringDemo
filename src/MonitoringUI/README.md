# Monitoring UI

A centralized web dashboard for monitoring and controlling multiple distributed services in real-time.

## Features

- **Multi-Service Monitoring**: Connect to and monitor multiple services simultaneously
- **Real-time Console Output**: Stream console logs from connected services
- **Interactive Controls**: Control each service independently with visual buttons
- **Dynamic Service Management**: Add new services on-the-fly
- **Keyboard Shortcuts**: Global keyboard shortcuts (F/S) affect all connected services
- **Auto-reconnect**: Automatic reconnection when services become available
- **Responsive Design**: Works on desktop and mobile devices

## Running the Dashboard

```bash
dotnet run
```

The dashboard will be available at: http://localhost:5000

## Usage

### Connecting to Services

1. **Default Service**: The Billing service is pre-configured and will auto-connect
2. **Add New Service**: Click the "+" button to add monitoring for additional services
3. **Configure URL**: Enter the service URL (e.g., `http://localhost:5050` for Billing)
4. **Connect**: Click the Connect button to establish connection

### Service Controls

Each connected service provides:
- **Connect/Disconnect**: Manage connection to the service
- **Increase Failure Rate (F)**: Increases the service's failure simulation
- **Decrease Failure Rate (S)**: Decreases the service's failure simulation
- **Clear Console**: Clears the console output for that service

### Keyboard Shortcuts

- **F key**: Increase failure rate for all connected services
- **S key**: Decrease failure rate for all connected services

## Architecture

The dashboard is a standalone web application that:
- Uses SignalR client library to connect to service hubs
- Maintains independent connections to multiple services
- Provides a unified interface for monitoring and control

## Service Requirements

For a service to be compatible with this dashboard, it must:
1. Expose a SignalR hub at `/loghub`
2. Implement the following hub methods:
   - `IncreaseFailureRate()`
   - `DecreaseFailureRate()`
   - `GetCurrentState()`
3. Send the following events:
   - `LogMessage`: Console output messages
   - `StateUpdate`: State change notifications
4. Configure CORS to allow connections from the dashboard origin

## Configuration

### Port Configuration

The dashboard runs on port 5000 by default. To change this, modify `Program.cs`:

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000); // Change this port
});
```

### Adding Default Services

To add more default services, modify the initialization in `index.html`:

```javascript
document.addEventListener('DOMContentLoaded', () => {
    // Add Billing service
    const billingService = addNewService('Billing Service', 'http://localhost:5050');
    
    // Add more services
    const salesService = addNewService('Sales Service', 'http://localhost:5051');
    const shippingService = addNewService('Shipping Service', 'http://localhost:5052');
    
    // Auto-connect after a delay
    setTimeout(() => {
        billingService.connect();
        salesService.connect();
        shippingService.connect();
    }, 1000);
});
```

## Troubleshooting

### Connection Issues

1. **Service not reachable**: Ensure the service is running and the URL is correct
2. **CORS errors**: Verify the service has CORS configured for the dashboard origin
3. **SignalR version mismatch**: Ensure compatible SignalR versions between services and dashboard

### Performance

- Console output is limited to 500 lines per service to maintain performance
- For high-volume services, consider implementing log filtering or aggregation