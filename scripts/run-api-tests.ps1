param([string]$BaseUrl = 'http://localhost:8081')
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:SCM4251_JWT_KEY) -or $env:SCM4251_JWT_KEY.Length -lt 32) { throw 'Set SCM4251_JWT_KEY to a secret of at least 32 characters.' }
$userToken = & "$PSScriptRoot\..\tools\New-ScmToken.ps1" -Role user
$adminToken = & "$PSScriptRoot\..\tools\New-ScmToken.ps1" -Role admin
$userHeaders = @{ Authorization = "Bearer $userToken" }
$adminHeaders = @{ Authorization = "Bearer $adminToken" }
$stamp = Get-Date -Format 'yyyyMMddHHmmss'
$id = "TX-$stamp"
$body = @{ transactionId=$id; resourceId='4251-R1'; quantity=5 } | ConvertTo-Json
$result = [ordered]@{}
$result.health = (Invoke-RestMethod "$BaseUrl/health").status
$result.create = (Invoke-RestMethod "$BaseUrl/api/orders" -Method Post -Headers $userHeaders -ContentType 'application/json' -Body $body).transactionId
$result.get = (Invoke-RestMethod "$BaseUrl/api/orders/$id" -Headers $userHeaders).transactionId
try { Invoke-RestMethod "$BaseUrl/api/orders/$id" -Method Put -Headers $userHeaders -ContentType 'application/json' -Body '{"resourceId":"4251-R1","quantity":6}' | Out-Null; $result.nonAdminPut = 'FAILED_EXPECTED_403' } catch { $result.nonAdminPut = [int]$_.Exception.Response.StatusCode }
$result.adminPut = (Invoke-RestMethod "$BaseUrl/api/orders/$id" -Method Put -Headers $adminHeaders -ContentType 'application/json' -Body '{"resourceId":"4251-R1","quantity":6}').quantity
Invoke-RestMethod "$BaseUrl/api/orders/$id" -Method Delete -Headers $adminHeaders | Out-Null
$result.delete = '204'
$result | ConvertTo-Json
