@echo off
echo Starting Monitoring Demo Services...
echo =====================================

echo Starting Billing Service (port 5050)...
start "Billing Service" cmd /k "cd src\Billing && dotnet run"

timeout /t 3 /nobreak > nul

echo Starting Monitoring UI (port 5000)...
start "Monitoring UI" cmd /k "cd src\MonitoringUI && dotnet run"

timeout /t 3 /nobreak > nul

echo Opening Monitoring UI in browser...
start http://localhost:5000

echo.
echo Services Started Successfully!
echo =====================================
echo Billing Service SignalR Hub: http://localhost:5050/loghub
echo Monitoring UI Dashboard: http://localhost:5000
echo.
pause