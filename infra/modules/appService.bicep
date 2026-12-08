param location string
param namePrefix string
param appServicePlanId string
param containerRegistryLoginServer string
param containerRegistryName string
param keyVaultName string
param dbConnectionSecretUri string
param jwtSecretUri string
param appInsightsConnectionString string
param corsAllowedOrigins string
param containerImage string = 'mcr.microsoft.com/dotnet/samples:aspnetapp' // placeholder until the first image push

var acrPullRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')
var keyVaultSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource registry 'Microsoft.ContainerRegistry/registries@2023-11-01-preview' existing = {
  name: containerRegistryName
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

resource api 'Microsoft.Web/sites@2023-12-01' = {
  name: '${namePrefix}-api'
  location: location
  identity: { type: 'SystemAssigned' }
  properties: {
    serverFarmId: appServicePlanId
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: 'DOCKER|${containerRegistryLoginServer}/${last(split(containerImage, '/'))}'
      acrUseManagedIdentityCreds: true
      appSettings: [
        { name: 'ASPNETCORE_ENVIRONMENT', value: 'Production' }
        { name: 'ConnectionStrings__Default', value: '@Microsoft.KeyVault(SecretUri=${dbConnectionSecretUri})' }
        { name: 'Jwt__Secret', value: '@Microsoft.KeyVault(SecretUri=${jwtSecretUri})' }
        { name: 'Cors__AllowedOrigins__0', value: corsAllowedOrigins }
        { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
        { name: 'WEBSITES_PORT', value: '8080' }
      ]
    }
  }
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, api.id, 'AcrPull')
  scope: registry
  properties: {
    principalId: api.identity.principalId
    roleDefinitionId: acrPullRoleId
    principalType: 'ServicePrincipal'
  }
}

resource keyVaultAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, api.id, 'KeyVaultSecretsUser')
  scope: keyVault
  properties: {
    principalId: api.identity.principalId
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalType: 'ServicePrincipal'
  }
}

output defaultHostName string = api.properties.defaultHostName
output appName string = api.name
