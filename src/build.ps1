# Script untuk build dan publish Pampam Desktop Control Center
Write-Host "Membangun Pampam (Release win-x64 Single-File)..." -ForegroundColor Cyan
Set-Location -Path $PSScriptRoot\pampam

dotnet publish -c Release -r win-x64 --no-self-contained -p:PublishSingleFile=true

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nSukses! pampam.exe di folder utama telah diperbarui." -ForegroundColor Green
} else {
    Write-Host "`nGagal melakukan build pampam." -ForegroundColor Red
}
