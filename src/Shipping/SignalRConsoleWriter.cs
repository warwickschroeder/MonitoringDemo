using Microsoft.AspNetCore.SignalR;
using System.Text;

namespace Shipping;

public class SignalRConsoleWriter : TextWriter
{
    private readonly TextWriter _originalWriter;
    private readonly IHubContext<ShippingHub> _hubContext;

    public SignalRConsoleWriter(TextWriter originalWriter, IHubContext<ShippingHub> hubContext)
    {
        _originalWriter = originalWriter;
        _hubContext = hubContext;
    }

    public override Encoding Encoding => _originalWriter.Encoding;

    public override void WriteLine(string? value)
    {
        _originalWriter.WriteLine(value);
        _ = _hubContext.Clients.All.SendAsync("LogMessage", value ?? string.Empty);
    }

    public override void Write(string? value)
    {
        _originalWriter.Write(value);
        _ = _hubContext.Clients.All.SendAsync("LogMessage", value ?? string.Empty);
    }

    public override void WriteLine()
    {
        _originalWriter.WriteLine();
        _ = _hubContext.Clients.All.SendAsync("LogMessage", string.Empty);
    }
}