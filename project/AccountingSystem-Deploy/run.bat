@echo off
title Accounting System Server
echo ============================================
echo   Accounting System - Starting Server
echo ============================================
echo.
echo URL: http://localhost:5000
echo Default login: admin@company.com / admin123
echo.
echo Press Ctrl+C to stop the server.
echo ============================================
dotnet AccountingSystem.dll --urls "http://0.0.0.0:5000"
pause
