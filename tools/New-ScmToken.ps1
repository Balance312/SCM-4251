param([ValidateSet('user','admin')][string]$Role = 'user', [int]$Minutes = 60, [string]$Issuer = 'scm-4251', [string]$Audience = 'scm-4251-client', [switch]$Expired)
$key = $env:SCM4251_JWT_KEY
if ([string]::IsNullOrWhiteSpace($key)) { throw 'Set SCM4251_JWT_KEY before generating a token.' }
function B64([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','-').Replace('/','_') }
$now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$issuedAt = if ($Expired) { $now - 7200 } else { $now }
$expiresAt = if ($Expired) { $now - 3600 } else { $now + ($Minutes * 60) }
$header = B64([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
$payload = B64([Text.Encoding]::UTF8.GetBytes((@{ sub='scm-user'; role=$Role; iss=$Issuer; aud=$Audience; iat=$issuedAt; exp=$expiresAt } | ConvertTo-Json -Compress)))
$unsigned = "$header.$payload"
$hmac = [Security.Cryptography.HMACSHA256]::new([Text.Encoding]::UTF8.GetBytes($key))
"$unsigned.$(B64($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($unsigned))))"
