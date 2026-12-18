param([string]$BaseUrl = 'http://localhost:8081')
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:SCM4251_JWT_KEY) -or $env:SCM4251_JWT_KEY.Length -lt 32) { throw 'Set SCM4251_JWT_KEY to a secret of at least 32 characters.' }
$root = Split-Path $PSScriptRoot -Parent
$tokenScript = Join-Path $root 'tools\New-ScmToken.ps1'
$user = & $tokenScript -Role user
$admin = & $tokenScript -Role admin
$expired = & $tokenScript -Role user -Expired
$wrongIssuer = & $tokenScript -Role user -Issuer 'wrong-issuer'
$wrongAudience = & $tokenScript -Role user -Audience 'wrong-audience'
$invalidSignature = $user.Substring(0, $user.Length - 1) + ($(if ($user[$user.Length - 1] -eq 'A') { 'B' } else { 'A' }))
$userHeaders = @{ Authorization = "Bearer $user" }
$adminHeaders = @{ Authorization = "Bearer $admin" }
$results = [ordered]@{}
function StatusOf([scriptblock]$Action) { try { & $Action | Out-Null; return 200 } catch { return [int]$_.Exception.Response.StatusCode } }
$results.health = (Invoke-RestMethod "$BaseUrl/health").status
$results.missingToken = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -ContentType 'application/json' -Body '{"transactionId":"NOAUTH","resourceId":"4251-R1","quantity":1}' }
$results.expiredToken = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -Headers @{Authorization="Bearer $expired"} -ContentType 'application/json' -Body '{"transactionId":"EXPIRED","resourceId":"4251-R1","quantity":1}' }
$results.wrongIssuer = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -Headers @{Authorization="Bearer $wrongIssuer"} -ContentType 'application/json' -Body '{"transactionId":"ISSUER","resourceId":"4251-R1","quantity":1}' }
$results.wrongAudience = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -Headers @{Authorization="Bearer $wrongAudience"} -ContentType 'application/json' -Body '{"transactionId":"AUDIENCE","resourceId":"4251-R1","quantity":1}' }
$results.invalidSignature = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -Headers @{Authorization="Bearer $invalidSignature"} -ContentType 'application/json' -Body '{"transactionId":"SIGNATURE","resourceId":"4251-R1","quantity":1}' }
Invoke-RestMethod "$BaseUrl/api/inventory-test/reset" -Method Post -Headers $adminHeaders | Out-Null
$id = 'TX-FULL-' + (Get-Date -Format 'HHmmss')
$created = Invoke-RestMethod "$BaseUrl/api/orders" -Method Post -Headers $userHeaders -ContentType 'application/json' -Body (@{transactionId=$id;resourceId='4251-R1';quantity=5}|ConvertTo-Json)
$results.create = $created.transactionId
$results.get = (Invoke-RestMethod "$BaseUrl/api/orders/$id" -Headers $userHeaders).transactionId
$results.nonAdminPut = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders/$id" -Method Put -Headers $userHeaders -ContentType 'application/json' -Body '{"resourceId":"4251-R1","quantity":6}' }
$results.adminPut = (Invoke-RestMethod "$BaseUrl/api/orders/$id" -Method Put -Headers $adminHeaders -ContentType 'application/json' -Body '{"resourceId":"4251-R1","quantity":6}').quantity
$soap = & "$root\tools\Invoke-SopAvailability.ps1" -BaseUrl $BaseUrl -ResourceId '4251-R1'
$results.soapStatus = $soap.StatusCode
$results.soapReflectsReservation = ([string]$soap.Content -match 'RemainingCapacity')
$deleteResponse = Invoke-WebRequest "$BaseUrl/api/orders/$id" -Method Delete -Headers $adminHeaders
$results.delete = $deleteResponse.StatusCode
$duplicateRelease = Invoke-RestMethod "$BaseUrl/api/inventory-test/release/$id" -Method Delete -Headers $adminHeaders
$results.duplicateReleaseRejected = (-not $duplicateRelease.success)
Invoke-RestMethod "$BaseUrl/api/inventory-test/reset" -Method Post -Headers $adminHeaders | Out-Null
$runId = Get-Date -Format 'HHmmssfff'
$exactId = "R1-EXACT-$runId"
$exact = Invoke-RestMethod "$BaseUrl/api/orders" -Method Post -Headers $adminHeaders -ContentType 'application/json' -Body (@{transactionId=$exactId;resourceId='4251-R1';quantity=4269}|ConvertTo-Json)
$results.r1ExactTwo = $exact.transactionId
$results.r1BelowMinimum = StatusOf { Invoke-WebRequest "$BaseUrl/api/orders" -Method Post -Headers $adminHeaders -ContentType 'application/json' -Body (@{transactionId="R1-BELOW-$runId";resourceId='4251-R1';quantity=1}|ConvertTo-Json) }
Invoke-RestMethod "$BaseUrl/api/inventory-test/reset" -Method Post -Headers $adminHeaders | Out-Null
$r2 = Invoke-RestMethod "$BaseUrl/api/orders" -Method Post -Headers $adminHeaders -ContentType 'application/json' -Body (@{transactionId="R2-FULL-$runId";resourceId='4251-R2';quantity=4276}|ConvertTo-Json)
$results.r2FullAccepted = $r2.resourceId
$results | ConvertTo-Json
