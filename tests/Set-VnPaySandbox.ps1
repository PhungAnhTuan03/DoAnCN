# For a new, approved KingJob Sandbox merchant. Keys are never passed as CLI arguments.
[CmdletBinding()]
param([switch]$IncludeWorker)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'WebTimViecThongMinh\WebTimViecThongMinh.csproj'
$localFile = Join-Path $root 'obj\vnpay.local.json'
$worker = Join-Path $root 'vnpay-worker'
$wrangler = Join-Path $worker 'node_modules\.bin\wrangler.cmd'
if ($IncludeWorker -and !(Test-Path -LiteralPath $wrangler)) {
    throw 'Run npm ci in vnpay-worker first.'
}
git -C $root check-ignore -q obj/vnpay.local.json
if ($LASTEXITCODE -ne 0) { throw 'The local settings file must be ignored by Git.' }
if (!(Test-Path -LiteralPath $localFile)) {
    New-Item -Path $localFile -ItemType File -Force | Out-Null
    $owner = [System.Security.Principal.WindowsIdentity]::GetCurrent().User
    $acl = Get-Acl -LiteralPath $localFile
    $acl.SetAccessRuleProtection($true, $false)
    $acl.SetAccessRule([System.Security.AccessControl.FileSystemAccessRule]::new($owner,'FullControl','Allow'))
    Set-Acl -LiteralPath $localFile -AclObject $acl
}
$acl = Get-Acl -LiteralPath $localFile
if (!$acl.AreAccessRulesProtected -or @($acl.Access).Count -ne 1 -or
    $acl.Access[0].IdentityReference.Value -ne [System.Security.Principal.WindowsIdentity]::GetCurrent().Name) {
    throw 'Local settings file is not restricted to the current user.'
}
$terminal = (Read-Host 'KingJob Sandbox vnp_TmnCode').Trim()
if ($terminal -notmatch '^[A-Za-z0-9]{8}$') { throw 'Invalid Sandbox terminal ID.' }
$inputSecret = Read-Host 'KingJob Sandbox vnp_HashSecret' -AsSecureString
try {
    $secret = [System.Net.NetworkCredential]::new('', $inputSecret).Password.Trim()
    if ($secret.Length -lt 16 -or $secret -match '\s') { throw 'Invalid Sandbox hash secret.' }
    $settings = @{ Vnpay = @{ TmnCode = $terminal; HashSecret = $secret } } | ConvertTo-Json -Compress
    $settings | dotnet user-secrets set --project $project | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not save .NET User Secrets.' }
    [IO.File]::WriteAllText($localFile, $settings)
    Write-Output 'Local settings saved. Restart the Development web app.'
    if ($IncludeWorker) {
        Push-Location $worker
        try {
            @{ VNP_TMN_CODE = $terminal; VNP_HASH_SECRET = $secret } | ConvertTo-Json -Compress |
                & $wrangler secret bulk --name kingjob-vnpay-sandbox
            if ($LASTEXITCODE -ne 0) { throw 'Worker secrets were not updated.' }
        } finally { Pop-Location }
    }
} finally {
    $inputSecret.Dispose()
    $secret = $settings = $null
}
