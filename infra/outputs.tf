output "kubectl_context" {
  description = "The kubectl context for this cluster."
  value       = kind_cluster.this.context_name
}

output "urls" {
  description = "Where each part opens on this computer, once it is deployed."
  value = {
    for name, port in local.published_ports : name => "http://localhost:${port.host_port}"
  }
}
