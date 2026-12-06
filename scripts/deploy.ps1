<#
.SYNOPSIS
    Publishes the API and deploys it to MonsterASP.

.DESCRIPTION
    MonsterASP does not accept application settings through Web Deploy, so the SMTP
    settings are read from the gitignored .env file and written into the published
    web.config as ASP.NET Core environment variables before syncing.

    Prefer setting the same variables in the MonsterASP panel
    (Control Panel -> Scripting -> Environment variables). Once they are set there,
    pass -SkipEnvInjection so web.config stays free of secrets.

.EXAMPLE
    ./scripts/deploy.ps1

.EXAMPLE
    ./scripts/deploy.ps1 -SkipPublish -SkipEnvInjection
#>
[CmdletBinding()]
param(
    [string]$PublishSettings = "$env:USERPROFILE\OneDrive\Desktop\nasij.runasp.net-WebDeploy.publishSettings",
    [string]$Configuration = "Release",
    [string]$HealthUrl = "https://nasij.runasp.net/healthz",
    [switch]$SkipPublish,
    [switch]$SkipEnvInjection
)

$ErrorActionPreference = "Stop"

$root = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root "src\Presentation\NasijGradProject.API\NasijGradProject.API.csproj"
$publishDirectory = Join-Path $root "artifacts\publish"
$webConfigPath = Join-Path $publishDirectory "web.config"
$msdeploy = "C:\Program Files\IIS\Microsoft Web Deploy V3\msdeploy.exe"

$environmentKeys = "SMTP_HOST", "SMTP_PORT", "SMTP_USER", "SMTP_PASSWORD", "EMAIL_FROM",
    "NASIJ_AI_BASE_URL", "NASIJ_AI_API_KEY", "NASIJ_AI_TIMEOUT_SECONDS", "NASIJ_AI_MAX_IMAGE_MB"

if (-not $SkipPublish) {
    Write-Host "Publishing $Configuration build..."
    dotnet publish $project -c $Configuration -o $publishDirectory --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }
}

if (-not $SkipEnvInjection) {
    $dotenvPath = Join-Path $root ".env"
    if (-not (Test-Path $dotenvPath)) { throw "Missing $dotenvPath." }

    # Values may contain spaces and angle brackets, so split on the first '=' only.
    $values = @{}
    foreach ($line in Get-Content $dotenvPath) {
        if ($line -notmatch "=" -or $line -match "^\s*#") { continue }

        $key, $value = $line.Split("=", 2)
        $key = $key.Trim()
        if ($environmentKeys -contains $key) { $values[$key] = $value.Trim() }
    }

    foreach ($required in "SMTP_USER", "SMTP_PASSWORD") {
        if (-not $values[$required]) { throw "$required is missing from .env." }
    }

    [xml]$webConfig = Get-Content $webConfigPath
    $aspNetCore = $webConfig.configuration.location."system.webServer".aspNetCore

    if ($aspNetCore.environmentVariables) {
        $aspNetCore.RemoveChild($aspNetCore.environmentVariables) | Out-Null
    }

    $environmentVariables = $webConfig.CreateElement("environmentVariables")
    foreach ($key in $environmentKeys) {
        if (-not $values[$key]) { continue }

        $variable = $webConfig.CreateElement("environmentVariable")
        $variable.SetAttribute("name", $key)
        $variable.SetAttribute("value", $values[$key])
        $environmentVariables.AppendChild($variable) | Out-Null
    }

    $aspNetCore.AppendChild($environmentVariables) | Out-Null
    $webConfig.Save($webConfigPath)
    Write-Host "Injected SMTP settings from .env into web.config."
}

if (-not (Test-Path $PublishSettings)) { throw "Publish settings not found: $PublishSettings" }
if (-not (Test-Path $msdeploy)) { throw "msdeploy not found: $msdeploy" }

[xml]$settings = Get-Content $PublishSettings
$profileData = $settings.publishData.publishProfile
$site = $profileData.msdeploySite
$computerName = "https://$($profileData.publishUrl):8172/msdeploy.axd?site=$site"

Write-Host "Deploying to $site..."
$arguments = @(
    "-verb:sync",
    "-source:contentPath=$publishDirectory",
    "-dest:contentPath=$site,computerName=$computerName,userName=$($profileData.userName),password=$($profileData.userPWD),authType=Basic",
    "-enableRule:DoNotDeleteRule",
    "-enableRule:AppOffline",
    "-allowUntrusted"
)

& $msdeploy @arguments
if ($LASTEXITCODE -ne 0) { throw "msdeploy failed with exit code $LASTEXITCODE." }

Write-Host "Deployed. Waiting for the app to come back online..."
for ($attempt = 1; $attempt -le 15; $attempt++) {
    Start-Sleep -Seconds 2
    $status = curl.exe -s -o NUL -w "%{http_code}" --max-time 10 $HealthUrl
    if ($status -eq "200") {
        Write-Host "healthz returned 200."
        break
    }

    if ($attempt -eq 15) { Write-Warning "healthz did not return 200 (last status: $status)." }
}
