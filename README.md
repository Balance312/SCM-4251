# SCM 4251 Retail Order Inventory

## Assignment configuration

This implementation uses assignment number `4251`, project `Retail`, resources `4251-R1` through `4251-R3`, and capacities `4271`, `4276`, and `4281`. Inventory always retains at least two units. The source of truth is `assignment-config.json`.

## Run locally

```powershell
$env:SCM4251_JWT_KEY = 'use-a-local-secret-at-least-32-characters'
dotnet run --project src/InventoryService --launch-profile http
dotnet run --project src/OrderService --launch-profile http
```

Generate a token in another PowerShell window:

```powershell
$env:SCM4251_JWT_KEY = 'use-a-local-secret-at-least-32-characters'
./tools/New-ScmToken.ps1 -Role user
./tools/New-ScmToken.ps1 -Role admin
```

REST and WebSocket use the Order service. The WebSocket endpoint is `ws://localhost:5186/ws/orders?access_token=TOKEN` for local dotnet run, or `ws://localhost:8081/ws/orders?access_token=TOKEN` for Docker. The console client accepts the token and optional WebSocket base URL: `dotnet run --project tools/WebSocketClient -- TOKEN ws://localhost:8081`. SOAP is at `/AvailabilityService.svc`; gRPC is internal and used by Order.

The generated OpenAPI document is available at `/openapi/v1.json` in Development; a reviewable contract is also checked in at `docs/openapi.yaml`. SOAP details and WSDL testing are documented in `docs/soap.md`.

## Docker

```powershell
docker compose build
docker compose up
```

The Order API is available at `http://localhost:8081` when using Docker Compose.

## Kubernetes

```powershell
docker build -t scm-4251-inventory:latest -f src/InventoryService/Dockerfile .
docker build -t scm-4251-order:latest -f src/OrderService/Dockerfile .
kind load docker-image scm-4251-inventory:latest scm-4251-order:latest
kubectl apply -f k8s
kubectl -n scm-4251 rollout status deployment/inventory
kubectl -n scm-4251 rollout status deployment/order
kubectl -n scm-4251 port-forward service/order 8080:8080
```

For the full automated sequence, run `./scripts/deploy-local.ps1`. The API scenario runner is `./scripts/run-api-tests.ps1`.

## REST example

```powershell
$headers = @{ Authorization = "Bearer $token" }
Invoke-RestMethod http://localhost:5186/api/orders -Method Post -Headers $headers -ContentType 'application/json' -Body '{"transactionId":"TX-1","resourceId":"4251-R1","quantity":5}'
```

The repository must not contain real JWT secrets. Replace the placeholder Kubernetes secret at deployment time in a real environment.
