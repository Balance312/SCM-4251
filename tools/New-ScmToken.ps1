param([ValidateSet('user','admin')][string]$Role = 'user', [int]$Minutes = 60)
$key = $env:SCM4251_JWT_KEY
if ([string]::IsNullOrWhiteSpace($key)) { throw 'Set SCM4251_JWT_KEY before generating a token.' }
function B64([byte[]]$bytes) { [Convert]::ToBase64String($bytes).TrimEnd('=').Replace('+','-').Replace('/','_') }
$now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$header = B64([Text.Encoding]::UTF8.GetBytes('{"alg":"HS256","typ":"JWT"}'))
$payload = B64([Text.Encoding]::UTF8.GetBytes((@{ sub='scm-user'; role=$Role; iss='scm-4251'; aud='scm-4251-client'; iat=$now; exp=$now + ($Minutes * 60) } | ConvertTo-Json -Compress)))
$unsigned = "$header.$payload"
$hmac = [Security.Cryptography.HMACSHA256]::new([Text.Encoding]::UTF8.GetBytes($key))
"$unsigned.$(B64($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($unsigned))))"
