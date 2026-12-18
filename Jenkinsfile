pipeline {
  agent {
    node {
      label 'built-in'
      customWorkspace 'C:/ProgramData/Jenkins/.jenkins/workspace/SCM-4251-clean'
    }
  }
  environment {
    IMAGE_TAG = "${BUILD_NUMBER}"
    NAMESPACE = 'scm-4251'
    KIND_CLUSTER = 'scm-4251'
    CONTAINER_TOOLS = 'C:\\Users\\sherif adel\\AppData\\Local\\Programs\\DockerDesktop\\resources\\bin;C:\\Users\\sherif adel\\AppData\\Local\\Microsoft\\WinGet\\Packages\\Kubernetes.kind_Microsoft.Winget.Source_8wekyb3d8bbwe'
  }
  stages {
    stage('Restore and test') {
      steps {
        bat 'dotnet restore SCM-4251.slnx'
        bat 'dotnet test SCM-4251.slnx --no-restore'
      }
    }
    stage('Build versioned images') {
      steps {
        bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && docker build -t scm-4251-inventory:%IMAGE_TAG% -f src/InventoryService/Dockerfile .'
        bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && docker build -t scm-4251-order:%IMAGE_TAG% -f src/OrderService/Dockerfile .'
      }
    }
    stage('Load images and deploy') {
      steps {
        withCredentials([string(credentialsId: 'scm4251-jwt-key', variable: 'SCM4251_JWT_KEY')]) {
          bat 'powershell -NoProfile -Command "if ($env:SCM4251_JWT_KEY.Length -lt 32) { exit 1 }"'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kind load docker-image scm-4251-inventory:%IMAGE_TAG% scm-4251-order:%IMAGE_TAG% --name %KIND_CLUSTER%'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kind export kubeconfig --name %KIND_CLUSTER%'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl apply -f k8s/namespace.yaml'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% create secret generic scm-4251-secrets --from-literal=SCM4251_JWT_KEY=%SCM4251_JWT_KEY% --dry-run=client -o yaml | kubectl apply -f -'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl apply -f k8s/inventory.yaml -f k8s/order.yaml'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% set image deployment/inventory inventory=scm-4251-inventory:%IMAGE_TAG%'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% set image deployment/order order=scm-4251-order:%IMAGE_TAG%'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% rollout status deployment/inventory --timeout=120s'
          bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% rollout status deployment/order --timeout=120s'
        }
      }
    }
    stage('Health check') {
      steps { bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ci-health-check.ps1' }
    }
  }
  post { always { bat 'set "PATH=%CONTAINER_TOOLS%;%PATH%" && kubectl -n %NAMESPACE% get pods -o wide' } }
}
