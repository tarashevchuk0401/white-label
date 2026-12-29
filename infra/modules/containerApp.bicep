param location string
param namePrefix string
param containerAppsEnvironmentId string
param containerRegistryLoginServer string
param containerRegistryName string
param keyVaultName string
param dbConnectionSecretUri string
param jwtSecretUri string
param appInsightsConnectionString string
param corsAllowedOrigins string
param aspNetCoreEnvironment string = 'Production'
param containerImage string = 'mcr.microsoft.com/dotnet/samples:aspnetapp' // placeholder until the first image push

var acrPullRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')
var keyVaultSecretsUserRoleId = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '4633458b-17de-408a-b874-0445c86b69e6')

resource registry 'Microsoft.ContainerRegistry/registries@2023-11-01-preview' existing = {
  name: containerRegistryName
}

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' existing = {
  name: keyVaultName
}

// A user-assigned identity, not system-assigned: its principalId exists the moment this resource
// is created, before the container app does. That lets the role assignments below be granted
// BEFORE the container app's first revision tries to use them. A system-assigned identity's
// principalId only exists once the container app itself is created, which would make the role
// assignments depend on the container app — and the container app's first revision needs to
// resolve the Key-Vault-backed secrets and authenticate to the registry during that very creation,
// before a same-deployment, dependent role assignment could possibly have been granted yet. That
// ordering problem is what "Operation expired" on the first deploy actually was.
resource identity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${namePrefix}-api-identity'
  location: location
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, identity.id, 'AcrPull')
  scope: registry
  properties: {
    principalId: identity.properties.principalId
    roleDefinitionId: acrPullRoleId
    principalType: 'ServicePrincipal'
  }
}

resource keyVaultAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(keyVault.id, identity.id, 'KeyVaultSecretsUser')
  scope: keyVault
  properties: {
    principalId: identity.properties.principalId
    roleDefinitionId: keyVaultSecretsUserRoleId
    principalType: 'ServicePrincipal'
  }
}

resource api 'Microsoft.App/containerApps@2024-03-01' = {
  name: '${namePrefix}-api'
  location: location
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identity.id}': {}
    }
  }
  properties: {
    managedEnvironmentId: containerAppsEnvironmentId
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
      }
      registries: [
        { server: containerRegistryLoginServer, identity: identity.id }
      ]
      secrets: [
        { name: 'db-connection', keyVaultUrl: dbConnectionSecretUri, identity: identity.id }
        { name: 'jwt-secret', keyVaultUrl: jwtSecretUri, identity: identity.id }
      ]
    }
    template: {
      containers: [
        {
          name: 'api'
          image: containerImage
          env: [
            { name: 'ASPNETCORE_ENVIRONMENT', value: aspNetCoreEnvironment }
            { name: 'ConnectionStrings__Default', secretRef: 'db-connection' }
            { name: 'Jwt__Secret', secretRef: 'jwt-secret' }
            { name: 'Cors__AllowedOrigins__0', value: corsAllowedOrigins }
            { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsightsConnectionString }
          ]
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
  dependsOn: [
    acrPull
    keyVaultAccess
  ]
}

output defaultHostName string = api.properties.configuration.ingress.fqdn
output appName string = api.name
