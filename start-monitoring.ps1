# PowerShell script to start both Billing service and Monitoring UI

Write-Host "Starting Monitoring Demo Services..." -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan

# Start Billing service in a new window
Write-Host "Starting Billing Service (port 5050)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'src\Billing'; dotnet run"

# Wait a moment for Billing to start
Start-Sleep -Seconds 3

# Start Monitoring UI in a new window
Write-Host "Starting Monitoring UI (port 5000)..." -ForegroundColor Yellow
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd 'src\MonitoringUI'; dotnet run"

# Wait for services to initialize
Start-Sleep -Seconds 3

# Open the Monitoring UI in default browser
Write-Host "Opening Monitoring UI in browser..." -ForegroundColor Yellow
Start-Process "http://localhost:5000"

Write-Host "" -ForegroundColor Green
Write-Host "Services Started Successfully!" -ForegroundColor Green
Write-Host "=====================================" -ForegroundColor Cyan
Write-Host "Billing Service SignalR Hub: http://localhost:5050/loghub" -ForegroundColor White
Write-Host "Monitoring UI Dashboard: http://localhost:5000" -ForegroundColor White
Write-Host "" -ForegroundColor White
Write-Host "Press any key to exit this window..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")