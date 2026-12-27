# Cluster Kubernetes local, em contêiner Docker (kind = Kubernetes in Docker).
# O provider não altera um cluster existente: mudar algo aqui recria o cluster.
resource "kind_cluster" "oficina" {
  name           = "oficina"
  node_image     = "kindest/node:v1.37.0@sha256:a1ed56cfb0e7b93589bdf97c8cd566405a265939e3620fc4f5de89adff580ae5"
  wait_for_ready = true

  kind_config {
    kind        = "Cluster"
    api_version = "kind.x-k8s.io/v1alpha4"

    node {
      role = "control-plane"

      # Service da API (NodePort 30080) -> http://localhost:8088
      extra_port_mappings {
        container_port = 30080
        host_port      = 8088
        listen_address = "127.0.0.1"
      }
    }
  }
}
