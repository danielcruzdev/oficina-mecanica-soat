variable "postgres_password" {
  description = "Senha do usuário oficina no PostgreSQL."
  type        = string
  sensitive   = true

  # Outros símbolos, como ";", quebrariam a connection string da API.
  validation {
    condition     = can(regex("^[A-Za-z0-9_-]{8,}$", var.postgres_password))
    error_message = "Use ao menos 8 caracteres, só com letras, números, hífen e sublinhado."
  }
}
