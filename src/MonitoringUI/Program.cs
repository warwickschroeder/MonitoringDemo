var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on a specific port
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5000); // Main monitoring UI port
});

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();

app.MapFallbackToFile("index.html");

Console.WriteLine("========================================");
Console.WriteLine("Monitoring UI");
Console.WriteLine("========================================");
Console.WriteLine("Web UI available at: http://localhost:5000");
Console.WriteLine("----------------------------------------");
Console.WriteLine("Press [CTRL+C] to exit");
Console.WriteLine("========================================");

app.Run();