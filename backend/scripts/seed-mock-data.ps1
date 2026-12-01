[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$connectionString = $env:ConnectionStrings__PostgresConnection
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    throw 'Set ConnectionStrings__PostgresConnection to the target PostgreSQL connection string before running this script.'
}

function Get-ConnectionValue {
    param([string[]]$Names)

    foreach ($name in $Names) {
        $pattern = '(?i)(?:^|;)\s*' +
            [regex]::Escape($name) +
            '\s*=\s*(?:"(?<quoted>(?:[^"]|"")*)"|(?<value>[^;]*))'
        $match = [regex]::Match($connectionString, $pattern)
        if ($match.Success) {
            if ($match.Groups['quoted'].Success) {
                return $match.Groups['quoted'].Value.Replace('""', '"')
            }

            return $match.Groups['value'].Value.Trim()
        }
    }

    return $null
}

$databaseName = Get-ConnectionValue -Names @('Database', 'Initial Catalog')
$hostName = Get-ConnectionValue -Names @('Host', 'Server', 'Data Source')
if ([string]::IsNullOrWhiteSpace($databaseName) -or
    [string]::IsNullOrWhiteSpace($hostName)) {
    throw 'The target connection string must explicitly specify its PostgreSQL Host and Database.'
}

if (-not $PSCmdlet.ShouldProcess(
    "PostgreSQL database '$databaseName' on '$hostName'",
    'Add or refresh Circuforge Sugar, Paper, Steel, and Cement mock data'
)) {
    return
}

$projectPath = Join-Path $PSScriptRoot '..\backend.csproj'
& dotnet run --project $projectPath -- seed-mock-data
if ($LASTEXITCODE -ne 0) {
    throw "Mock data seeding failed with exit code $LASTEXITCODE."
}
