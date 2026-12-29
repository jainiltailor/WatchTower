# Prometheus, Alertmanager and Grafana from the kube-prometheus-stack Helm chart, pinned to one version.
# The chart also installs the Prometheus Operator, which turns ServiceMonitor and PrometheusRule
# resources into Prometheus configuration.

provider "helm" {
  kubernetes = {
    host                   = kind_cluster.this.endpoint
    client_certificate     = kind_cluster.this.client_certificate
    client_key             = kind_cluster.this.client_key
    cluster_ca_certificate = kind_cluster.this.cluster_ca_certificate
  }
}

resource "helm_release" "monitoring" {
  name       = "monitoring"
  namespace  = kubernetes_namespace_v1.this["monitoring"].metadata[0].name
  repository = "https://prometheus-community.github.io/helm-charts"
  chart      = "kube-prometheus-stack"
  version    = "96.9.4"

  values = [
    file("${path.module}/values/kube-prometheus-stack.yaml"),
    # WatchTower's alert rules, kept in Prometheus's own format in alerts/ so promtool can test them.
    # The chart turns them into a PrometheusRule resource.
    yamlencode({
      additionalPrometheusRulesMap = {
        watchtower = yamldecode(file("${path.module}/../alerts/watchtower-rules.yaml"))
      }
    }),
    # Where alerts go and how they are grouped: emails to Mailpit, kept in alerts/ so amtool can check it.
    yamlencode({
      alertmanager = {
        config = yamldecode(file("${path.module}/../alerts/alertmanager.yaml"))
      }
    }),
  ]

  set_sensitive = [
    {
      name  = "grafana.adminPassword"
      value = var.grafana_admin_password
    }
  ]

  # Wait until every pod is ready, so up.ps1 only goes on once Prometheus can accept ServiceMonitors.
  wait    = true
  timeout = 900
}
