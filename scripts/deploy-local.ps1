$ErrorActionPreference = 'Stop'
dotnet test SCM-4251.slnx
docker build -t scm-4251-inventory:latest -f src/InventoryService/Dockerfile .
docker build -t scm-4251-order:latest -f src/OrderService/Dockerfile .
kind load docker-image scm-4251-inventory:latest scm-4251-order:latest
kubectl apply -f k8s
kubectl -n scm-4251 rollout status deployment/inventory --timeout=120s
kubectl -n scm-4251 rollout status deployment/order --timeout=120s
kubectl -n scm-4251 get pods -o wide
