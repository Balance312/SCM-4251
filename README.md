# SCM 4251 Retail Order Inventory

## Assignment configuration

This implementation uses assignment number `4251`, project `Retail`, resources `4251-R1` through `4251-R3`, and capacities `4271`, `4276`, and `4281`. Inventory must retain at least two units only for `4251-R1`; `4251-R2` and `4251-R3` use normal non-negative capacity limits. The source of truth is `assignment-config.json`.

## Run locally

```powershell
$env:SCM4251_JWT_KEY = Read-Host 'Enter SCM4251_JWT_KEY'
dotnet run --project src/InventoryService --launch-profile http
dotnet run --project src/OrderService --launch-profile http
```

Generate a token in another PowerShell window:

```powershell
$env:SCM4251_JWT_KEY = Read-Host 'Enter SCM4251_JWT_KEY'
./tools/New-ScmToken.ps1 -Role user
./tools/New-ScmToken.ps1 -Role admin
```

REST and WebSocket use the Order service. The WebSocket endpoint is `ws://localhost:5186/ws/orders?access_token=TOKEN` for local dotnet run, or `ws://localhost:8081/ws/orders?access_token=TOKEN` for Docker. The console client accepts the token and optional WebSocket base URL: `dotnet run --project tools/WebSocketClient -- TOKEN ws://localhost:8081`. SOAP is at `/AvailabilityService.svc`; gRPC is internal and used by Order.

The generated OpenAPI document is available at `/openapi/v1.json` in Development; a reviewable contract is also checked in at `docs/openapi.yaml`. SOAP details and WSDL testing are documented in `docs/soap.md`.

## Docker

```powershell
docker compose build
$env:SCM4251_JWT_KEY = Read-Host 'Enter SCM4251_JWT_KEY'
docker compose up
```

The Order API is available at `http://localhost:8081` when using Docker Compose.

## Kubernetes

```powershell
docker build -t scm-4251-inventory:latest -f src/InventoryService/Dockerfile .
docker build -t scm-4251-order:latest -f src/OrderService/Dockerfile .
kind load docker-image scm-4251-inventory:latest scm-4251-order:latest --name scm-4251
kubectl apply -f k8s
kubectl -n scm-4251 rollout status deployment/inventory
kubectl -n scm-4251 rollout status deployment/order
kubectl -n scm-4251 port-forward service/order 8080:8080
```

For the full automated sequence, set `SCM4251_JWT_KEY` in the process environment and run `./scripts/deploy-local.ps1`. The API scenario runner is `./scripts/run-api-tests.ps1`; the complete REST/JWT/business-rule/SOAP runner is `./scripts/run-full-validation.ps1`. Kubernetes uses ClusterIP for both services; use the port-forward command above for local REST/WebSocket testing. Jenkins expects a secret-text credential named `scm4251-jwt-key` and runs the restore, test, versioned-image, kind-load, deploy, rollout, and health-check sequence. `k8s/secret.yaml` is a non-usable template and is not applied by the deployment scripts.

The xUnit tests in `tests/SCM4251.Tests` call the real `InventoryGrpcServer` implementation. They cover reservation state, exact Resource 1 minimum, Resource 2 and Resource 3 capacity, duplicate release, and rejected-operation state preservation. The PowerShell integration runners execute the live Docker services for REST, JWT, gRPC failure, SOAP, WebSocket, and consistency scenarios. Fresh timestamped evidence is written under `logs/`.

## REST example

```powershell
$headers = @{ Authorization = "Bearer $token" }
Invoke-RestMethod http://localhost:5186/api/orders -Method Post -Headers $headers -ContentType 'application/json' -Body '{"transactionId":"TX-1","resourceId":"4251-R1","quantity":5}'
```

The repository must not contain real JWT secrets. Replace the placeholder Kubernetes secret at deployment time in a real environment.
