# Fornece ao HPA o consumo de CPU e memória dos pods. O kind não traz esse componente.
resource "helm_release" "metrics_server" {
  name       = "metrics-server"
  namespace  = "kube-system"
  repository = "https://kubernetes-sigs.github.io/metrics-server/"
  chart      = "metrics-server"
  version    = "3.14.0"

  # O kubelet do kind usa certificado autoassinado.
  set = [{
    name  = "args[0]"
    value = "--kubelet-insecure-tls"
  }]
}
