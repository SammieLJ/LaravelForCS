# Prints a one-hour token for LOCAL DEVELOPMENT, signed with the key in $env:Authentication__Jwt__SigningKey.
# Real applications get tokens from an identity provider.
# Usage: scripts/dev-token.ps1 <issuer-and-audience> [permission ...]
param(
    [Parameter(Mandatory = $true, Position = 0)][string] $Issuer,
    [Parameter(ValueFromRemainingArguments = $true)][string[]] $Permission
)
$ErrorActionPreference = 'Stop'
$key = $env:Authentication__Jwt__SigningKey
if (-not $key) { throw 'Set $env:Authentication__Jwt__SigningKey to the key the application uses.' }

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
