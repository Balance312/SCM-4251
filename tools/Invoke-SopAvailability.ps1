param([string]$BaseUrl = 'http://localhost:5186', [string]$ResourceId = '4251-R1')
$xml = Get-Content -Raw "$PSScriptRoot\soap-availability-request.xml"
$xml = $xml.Replace('4251-R1', $ResourceId)
Invoke-WebRequest -Uri "$BaseUrl/AvailabilityService.svc" -Method Post -ContentType 'text/xml; charset=utf-8' -Headers @{ SOAPAction = 'http://scm4251.example.com/soap/IAvailabilitySoapService/GetAvailabilityAsync' } -Body $xml
