# Applies the migration script to one database. If the SQL server's firewall blocks this runner, it adds a rule for the runner's address only.
#   migrate-database.ps1 -Database <name>     open the firewall if needed, then migrate
#   migrate-database.ps1 -Cleanup             remove the rule this job added (run it in a step with "if: always()")
# Needs: SQL_SERVER_NAME, SQL_SUB, SQL_RG in the environment, and `az login` done.
# It only ever creates or deletes firewall rules whose names start with "github-deploy-". The deploy workflow's concurrency group means only one
# deployment runs at a time, so any such rule found at the start was left by a runner that died before cleaning up.
param(
    [string] $Database,
    [string] $ScriptFile = 'release/migrate.sql',
    [switch] $Cleanup,
    [int] $WaitSeconds = 300,
    [int] $RetrySeconds = 15
)
$ErrorActionPreference = 'Stop'
$prefix = 'github-deploy-'
$server = @('--subscription', $env:SQL_SUB, '-g', $env:SQL_RG, '-s', $env:SQL_SERVER_NAME)

# A failing native command does not stop PowerShell by itself.
function Invoke-Az {
    $output = az @args
    if ($LASTEXITCODE -ne 0) { throw "az $($args[0..3] -join ' ') failed." }
    $output
}

function Remove-Rule([string] $name) {
    if (-not $name.StartsWith($prefix)) { throw "Refusing to delete '$name': it is not a rule this pipeline makes." }
    Invoke-Az sql server firewall-rule delete @server -n $name | Out-Null
    Write-Host "Removed firewall rule $name"
}

if ($Cleanup) {
    if ($env:FIREWALL_RULE) { Remove-Rule $env:FIREWALL_RULE } else { Write-Host 'No firewall rule was added.' }
    return
}
if (-not $Database) { throw 'Give -Database.' }

foreach ($stale in @(Invoke-Az sql server firewall-rule list @server --query "[?starts_with(name, '$prefix')].name" -o tsv)) {
    if ($stale) { Remove-Rule $stale }
}

$token = Invoke-Az account get-access-token --resource https://database.windows.net/ --query accessToken -o tsv
$connection = @{ ServerInstance = "$($env:SQL_SERVER_NAME).database.windows.net"; Database = $Database; AccessToken = $token }

function Test-Database { Invoke-Sqlcmd @connection -Query 'SELECT 1' -ConnectionTimeout 30 -ErrorAction Stop | Out-Null }

try {
    Test-Database
    Write-Host 'The firewall already allows this runner. No rule is needed.'
}
catch {
    # The server's own message gives the address it saw. Any other failure is not the firewall's, so it is passed on.
    if ($_.Exception.Message -notmatch "Client\s+with\s+IP\s+address\s+'(\d{1,3}(?:\.\d{1,3}){3})'\s+is\s+not\s+allowed") { throw }
    $address = $Matches[1]
    $rule = "$prefix$($env:GITHUB_RUN_ID)-$($env:GITHUB_RUN_ATTEMPT)-$($env:GITHUB_JOB)"
    # Recorded before it is created, so cleanup still happens if creating it half works.
    "FIREWALL_RULE=$rule" | Out-File -FilePath $env:GITHUB_ENV -Append -Encoding utf8
    Invoke-Az sql server firewall-rule create @server -n $rule --start-ip-address $address --end-ip-address $address | Out-Null
    Write-Host "The firewall blocked this runner. Added rule $rule for $address only; waiting for it to take effect."

    $deadline = (Get-Date).AddSeconds($WaitSeconds)
    while ($true) {
        try { Test-Database; break }
        catch {
            if ((Get-Date) -ge $deadline) { throw }
            Start-Sleep -Seconds $RetrySeconds
        }
    }
}

Invoke-Sqlcmd @connection -InputFile $ScriptFile -QueryTimeout 600 -ErrorAction Stop
Write-Host "Migrated $Database"
