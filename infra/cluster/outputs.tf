output "contexto" {
  description = "Contexto do kubectl que aponta para o cluster."
  value       = kind_cluster.oficina.context_name
}
