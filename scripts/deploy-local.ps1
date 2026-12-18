$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:SCM4251_JWT_KEY) -or $env:SCM4251_JWT_KEY.Length -lt 32) { throw 'Set SCM4251_JWT_KEY to a secret of at least 32 characters.' }
dotnet test SCM-4251.slnx
if ($LASTEXITCODE -ne 0) { throw 'dotnet test failed.' }
docker build -t scm-4251-inventory:latest -f src/InventoryService/Dockerfile .
if ($LASTEXITCODE -ne 0) { throw 'Inventory image build failed.' }
docker build -t scm-4251-order:latest -f src/OrderService/Dockerfile .
if ($LASTEXITCODE -ne 0) { throw 'Order image build failed.' }
kind load docker-image scm-4251-inventory:latest scm-4251-order:latest --name scm-4251
if ($LASTEXITCODE -ne 0) { throw 'kind image load failed.' }
kubectl apply -f k8s/namespace.yaml
if ($LASTEXITCODE -ne 0) { throw 'Kubernetes apply failed.' }
kubectl -n scm-4251 create secret generic scm-4251-secrets --from-literal=SCM4251_JWT_KEY=$env:SCM4251_JWT_KEY --dry-run=client -o yaml | kubectl apply -f -
if ($LASTEXITCODE -ne 0) { throw 'Kubernetes secret creation failed.' }
kubectl apply -f k8s/inventory.yaml -f k8s/order.yaml
if ($LASTEXITCODE -ne 0) { throw 'Kubernetes deployment apply failed.' }
kubectl -n scm-4251 rollout status deployment/inventory --timeout=120s
if ($LASTEXITCODE -ne 0) { throw 'Inventory rollout failed.' }
kubectl -n scm-4251 rollout status deployment/order --timeout=120s
if ($LASTEXITCODE -ne 0) { throw 'Order rollout failed.' }
kubectl -n scm-4251 get pods -o wide
