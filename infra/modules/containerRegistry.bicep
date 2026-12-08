param location string
param namePrefix string

resource registry 'Microsoft.ContainerRegistry/registries@2023-11-01-preview' = {
  name: replace('${namePrefix}acr', '-', '')
  location: location
  sku: { name: 'Basic' }
  properties: {
    adminUserEnabled: false
  }
}

output registryId string = registry.id
output loginServer string = registry.properties.loginServer
