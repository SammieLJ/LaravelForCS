# Prints a one-hour token for LOCAL DEVELOPMENT. Real applications get tokens from an identity provider.
# With -Project the signing key is read from that project's user secrets; otherwise from
# $env:Authentication__Jwt__SigningKey.
# Usage: scripts/dev-token.ps1 [-Project <dir>] <issuer-and-audience> [permission ...]
param(
    [Parameter(Mandatory = $true, Position = 0)][string] $Issuer,
    [Parameter(ValueFromRemainingArguments = $true)][string[]] $Permission,
    [string] $Project
)
$ErrorActionPreference = 'Stop'
if ($Project) {
    $name = 'Authentication:Jwt:SigningKey = '
    $line = dotnet user-secrets list --project $Project | Where-Object { $_.StartsWith($name) } | Select-Object -First 1
    if (-not $line) { throw "No Authentication:Jwt:SigningKey in the user secrets of '$Project'." }
    $key = $line.Substring($name.Length)
} else {
    $key = $env:Authentication__Jwt__SigningKey
    if (-not $key) { throw 'Use -Project <dir>, or set $env:Authentication__Jwt__SigningKey to the key the application uses.' }
}

function ConvertTo-Base64Url([byte[]] $Bytes) {
    [Convert]::ToBase64String($Bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_')
}

$utf8 = [System.Text.Encoding]::UTF8
$claims = [ordered]@{
    iss        = $Issuer
    aud        = $Issuer
    sub        = 'dev'
    exp        = [DateTimeOffset]::UtcNow.AddHours(1).ToUnixTimeSeconds()
    permission = @($Permission | Where-Object { $_ })
}
$header = ConvertTo-Base64Url $utf8.GetBytes('{"alg":"HS256","typ":"JWT"}')
$payload = ConvertTo-Base64Url $utf8.GetBytes(($claims | ConvertTo-Json -Compress))
$hmac = New-Object System.Security.Cryptography.HMACSHA256
$hmac.Key = $utf8.GetBytes($key)
$signature = ConvertTo-Base64Url $hmac.ComputeHash($utf8.GetBytes("$header.$payload"))
"$header.$payload.$signature"
