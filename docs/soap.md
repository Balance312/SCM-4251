# SOAP 1.1 contract and test

The executable SOAP 1.1 endpoint is `/AvailabilityService.svc`. SoapCore generates the WSDL from `IAvailabilitySoapService`; inspect it at:

```text
http://localhost:8081/AvailabilityService.svc?wsdl
```

The request body is in `tools/soap-availability-request.xml` and can be executed with:

```powershell
./tools/Invoke-SopAvailability.ps1 -BaseUrl http://localhost:8081 -ResourceId 4251-R1
```

Use `tools/soap-invalid-request.xml` with `Invoke-WebRequest` to demonstrate the SOAP Fault for an invalid resource ID.
