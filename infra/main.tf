# A local Kubernetes cluster in Docker (kind), and the namespaces WatchTower uses.
# Everything runs on this computer and costs nothing. "terraform destroy" removes all of it.

resource "kind_cluster" "this" {
  name           = var.cluster_name
  node_image     = var.node_image
  wait_for_ready = true

  kind_config {
    kind        = "Cluster"
    api_version = "kind.x-k8s.io/v1alpha4"

    # One node is enough for a local cluster. Its ports are published on 127.0.0.1 only, so nothing is
    # reachable from other computers. Each pair maps a Kubernetes NodePort to a port on this computer.
    node {
      role = "control-plane"

      dynamic "extra_port_mappings" {
        for_each = local.published_ports
        content {
          container_port = extra_port_mappings.value.node_port
          host_port      = extra_port_mappings.value.host_port
          listen_address = "127.0.0.1"
        }
      }
    }
  }
}

locals {
  # host_port: where it opens on this computer. node_port: the NodePort its Kubernetes Service uses.
  published_ports = {
    watchtower   = { host_port = 8090, node_port = 30080 }
    supplygrid   = { host_port = 8088, node_port = 30088 }
    grafana      = { host_port = 3000, node_port = 30300 }
    prometheus   = { host_port = 9090, node_port = 30090 }
    alertmanager = { host_port = 9093, node_port = 30093 }
    mailpit      = { host_port = 8025, node_port = 30025 }
  }

  namespaces = ["watchtower", "supplygrid", "monitoring"]
}

provider "kubernetes" {
  host                   = kind_cluster.this.endpoint
  client_certificate     = kind_cluster.this.client_certificate
  client_key             = kind_cluster.this.client_key
  cluster_ca_certificate = kind_cluster.this.cluster_ca_certificate
}

resource "kubernetes_namespace_v1" "this" {
  for_each = toset(local.namespaces)

  metadata {
    name = each.value
    labels = {
      "app.kubernetes.io/part-of" = "watchtower"
    }
  }
}
