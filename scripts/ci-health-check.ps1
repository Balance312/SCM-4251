$ErrorActionPreference = 'Stop'
$port = 18080
$forward = Start-Process kubectl -ArgumentList @('-n','scm-4251','port-forward','service/order',"$port`:8080") -PassThru -WindowStyle Hidden
try {
    Start-Sleep -Seconds 3
    $response = Invoke-WebRequest "http://localhost:$port/health" -UseBasicParsing
    if ($response.StatusCode -ne 200) { throw "Health check returned $($response.StatusCode)." }
    Write-Host "Order health check passed: $($response.Content)"
}
finally {
    Stop-Process -Id $forward.Id -Force -ErrorAction SilentlyContinue
}
