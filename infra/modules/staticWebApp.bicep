param location string
param namePrefix string
param skuName string = 'Free'

resource staticSite 'Microsoft.Web/staticSites@2023-12-01' = {
  name: '${namePrefix}-web'
  location: location
  sku: { name: skuName, tier: skuName }
  properties: {
    // CI/CD pushes builds directly (see deploy.yml); no GitHub-integration build config here.
    buildProperties: {
      skipGithubActionWorkflowGeneration: true
    }
  }
}

output defaultHostname string = staticSite.properties.defaultHostname
output staticSiteName string = staticSite.name
