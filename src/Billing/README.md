# Billing Service

The Billing service is a message processing endpoint with real-time monitoring capabilities via SignalR.

## Features

- **Message Processing**: Handles OrderPlaced messages via NServiceBus
- **Failure Simulation**: Configurable failure rate for testing resilience
- **Real-time Monitoring**: Exposes SignalR hub for external monitoring
- **Console Controls**: Interactive keyboard controls for adjusting failure rate

## Running the Service

```bash
dotnet run
```

The service will:
- Start the NServiceBus endpoint
- Expose a SignalR hub at: http://localhost:5050/loghub
- Display console interface with keyboard controls

## SignalR Hub API

The service exposes a SignalR hub at `/loghub` with the following methods:

### Client Methods (you can invoke these)
- `IncreaseFailureRate()`: Increases the failure simulation rate
- `DecreaseFailureRate()`: Decreases the failure simulation rate  
- `GetCurrentState()`: Requests the current failure rate state

### Server Events (you can listen to these)
- `LogMessage`: Receives console output messages
- `StateUpdate`: Receives failure rate state updates

## Console Controls

- **F key**: Increase failure rate
- **S key**: Decrease failure rate
- **CTRL+C**: Exit the service

## Connecting External Monitoring

The service is configured to accept connections from the MonitoringUI project running at http://localhost:5000.

To connect from other origins, update the CORS policy in `Program.cs`:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMonitoringUI",
        builder => builder
            .WithOrigins("http://localhost:5000", "http://your-other-origin")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials());
});
```

## Architecture

- **SignalRConsoleWriter**: Redirects console output to connected SignalR clients
- **LogHub**: SignalR hub handling real-time communication
- **SimulationEffects**: Manages failure simulation state

## Port Configuration

The SignalR hub runs on port 5050 by default. To change this, modify the port in `Program.cs`:

```csharp
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5050); // Change this port as needed
});
```