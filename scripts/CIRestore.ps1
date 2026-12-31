<#
.Synopsis
    Restores objects serialized in the CI repository into the database.
.Description
    Also applies the database migrations listed in the Before.txt and After.txt files of the CI repository.
#>
param (
    # Displays time elapsed for the restore operation including migrations
    [switch] $DisplayTimeElapsed
)

$originalLocation = Get-Location
Set-Location -Path $PSScriptRoot/../src/TrainingGuides.Web

$configuration = "Release"
if (Test-Path "bin/Debug") {
    $configuration = "Debug"
}

Write-Host 'Restoring CI files'

$sw = [System.Diagnostics.Stopwatch]::StartNew()

# Runs the migrations from Before.txt, the restore, and then the migrations from After.txt
dotnet run --no-build -c "$configuration" -- --kxp-ci-restore --enable-migrations

$sw.Stop()

if ($LASTEXITCODE -ne 0) {
    Set-Location -Path $originalLocation
    Write-Error "CI restore failed."
    Read-Host -Prompt "Press Enter to exit"
    exit 1
}

Write-Host 'CI files restored'

if ($DisplayTimeElapsed) {
    Write-Host "Time Elapsed: $($sw.Elapsed)"
}

Set-Location -Path $originalLocation

Read-Host -Prompt "Press Enter to exit"
