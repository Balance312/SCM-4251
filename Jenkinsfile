pipeline {
  agent any
  stages {
    stage('Test') { steps { bat 'dotnet test SCM-4251.slnx' } }
    stage('Build images') { steps {
      bat 'docker build -t scm-4251-inventory:latest -f src/InventoryService/Dockerfile .'
      bat 'docker build -t scm-4251-order:latest -f src/OrderService/Dockerfile .'
    } }
    stage('Deploy') { steps {
      bat 'kubectl apply -f k8s/namespace.yaml -f k8s/secret.yaml -f k8s/inventory.yaml -f k8s/order.yaml'
      bat 'kubectl -n scm-4251 rollout status deployment/inventory'
      bat 'kubectl -n scm-4251 rollout status deployment/order'
    } }
  }
}
