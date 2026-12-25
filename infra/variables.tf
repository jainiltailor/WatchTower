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
