@echo off
cd /d "%~dp0project\AccountingSystem"
echo Starting Accounting ERP System...
echo Open http://localhost:5000 in your browser
echo Default login: admin@company.com / admin123
start http://localhost:5000
dotnet run --urls http://localhost:5000
pause
