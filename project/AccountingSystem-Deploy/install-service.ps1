# Install AccountingSystem as a Windows service
# Run this script as Administrator

$serviceName = "AccountingSystem"
$serviceDisplayName = "Accounting System Server"
$exePath = "$PSScriptRoot\AccountingSystem.exe"
$dllPath = "$PSScriptRoot\AccountingSystem.dll"

if (-NOT ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator"))
{
    Write-Host "This script must be run as Administrator!" -ForegroundColor Red
    exit 1
}

# Check if service already exists
if (Get-Service $serviceName -ErrorAction SilentlyContinue)
{
    Write-Host "Service '$serviceName' already exists. Stopping and removing..." -ForegroundColor Yellow
    Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviceName
    Start-Sleep -Seconds 2
}

# Create the service
New-Service -Name $serviceName `
    -DisplayName $serviceDisplayName `
    -Description "Multi-tenant accounting system with AI-powered analytics" `
    -BinaryPathName "dotnet.exe `"$dllPath`" --urls http://0.0.0.0:5000" `
    -StartupType Automatic

# Give service permissions to write to the directory
$acl = Get-Acl $PSScriptRoot
$permission = "NT SERVICE\$serviceName","FullControl","ContainerInherit,ObjectInherit","None","Allow"
$accessRule = New-Object System.Security.AccessControl.FileSystemAccessRule $permission
$acl.SetAccessRule($accessRule)
Set-Acl $PSScriptRoot $acl

Start-Service $serviceName
Start-Sleep -Seconds 3

$status = Get-Service $serviceName
if ($status.Status -eq "Running")
{
    Write-Host "Service installed and running!" -ForegroundColor Green
    Write-Host "Open http://localhost:5000 in your browser" -ForegroundColor Cyan
}
else
{
    Write-Host "Service failed to start. Check event logs." -ForegroundColor Red
}
