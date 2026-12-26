param([string]$BaseUrl = 'http://localhost:5155')

$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')

# Read-only checks. A rendered fallback page can return 200 even when SQL fails.
foreach ($path in @(
    '/', '/?pageNumber=0', '/Home/ListJob?pageNumber=2147483647',
    '/Home/SearchJobs?job_name=dotnet', '/Home/ListCompany', '/Home/ViewPost',
    '/Identity/Account/Login', '/Identity/Account/Register', '/api/Jobs'
)) {
    $response = Invoke-WebRequest -Uri "$BaseUrl$path" -UseBasicParsing -TimeoutSec 20
    if ($response.StatusCode -ne 200 -or $response.Content -match 'SQL Server \(SQLEXPRESS\)|Microsoft\.Data\.SqlClient\.SqlException') {
        throw "Unexpected response from $path"
    }
    if ($path -eq '/api/Jobs') {
        if ($response.Content.TrimStart() -notmatch '^\[') { throw 'Expected a JSON array of jobs' }
        $null = ConvertFrom-Json -InputObject $response.Content
    }
    Write-Output "OK $path"
}
