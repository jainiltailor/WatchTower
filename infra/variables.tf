variable "cluster_name" {
  description = "Name of the kind cluster. kubectl uses the context kind-<name>."
  type        = string
  default     = "watchtower"
}

variable "node_image" {
  description = "The kind node image, which sets the Kubernetes version. Pinned so the cluster is the same every time."
  type        = string
  default     = "kindest/node:v1.35.1"
}

variable "grafana_admin_password" {
  description = "Password for Grafana's admin user. up.ps1 passes it from .env as TF_VAR_grafana_admin_password."
  type        = string
  sensitive   = true
}
