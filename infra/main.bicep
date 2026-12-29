targetScope = 'resourceGroup'

@description('Short environment name, e.g. dev, staging, prod. Used to namespace every resource.')
param environmentName string

@description('Azure region for all resources except the Static Web App, which has a much smaller supported-region list.')
param location string = resourceGroup().location

@description('Azure region for the Static Web App. Must be one of: centralus, eastus2, westus2, westeurope, eastasia — Static Web Apps is not available in every region other resource types support (e.g. not eastus).')
param staticWebAppLocation string = 'eastus2'

@description('Postgres administrator login.')
param postgresAdminLogin string = 'whitelabel'

@secure()
@description('Postgres administrator password. Pass via a GitHub secret at deploy time — never commit it.')
param postgresAdminPassword string

@secure()
@description('JWT signing secret, at least 32 characters. Pass via a GitHub secret at deploy time.')
param jwtSecret string

@description('Allowed CORS origin for the API: the Static Web App hostname.')
param corsAllowedOrigin string = ''

@description('Postgres SKU name. Bump for staging/prod via the matching parameters file.')
param postgresSkuName string = 'Standard_B1ms'

@description('Postgres SKU tier. Bump for staging/prod via the matching parameters file.')
param postgresSkuTier string = 'Burstable'

@description('Static Web App SKU. Bump for staging/prod via the matching parameters file.')
param staticWebAppSku string = 'Free'

var namePrefix = 'wl-${environmentName}'
var postgresConnectionString = 'Host=${postgres.outputs.fqdn};Port=5432;Database=${postgres.outputs.databaseName};Username=${postgresAdminLogin};Password=${postgresAdminPassword};Ssl Mode=Require'

module observability 'modules/observability.bicep' = {
  name: 'observability'
  params: {
    location: location
    namePrefix: namePrefix
  }
}

module containerRegistry 'modules/containerRegistry.bicep' = {
  name: 'containerRegistry'
  params: {
    location: location
    namePrefix: namePrefix
  }
}

module postgres 'modules/postgres.bicep' = {
  name: 'postgres'
  params: {
    location: location
    namePrefix: namePrefix
    administratorLogin: postgresAdminLogin
    administratorPassword: postgresAdminPassword
    skuName: postgresSkuName
    skuTier: postgresSkuTier
  }
}

module keyVault 'modules/keyVault.bicep' = {
  name: 'keyVault'
  params: {
    location: location
    namePrefix: namePrefix
    postgresConnectionString: postgresConnectionString
    jwtSecret: jwtSecret
  }
}

module containerAppsEnvironment 'modules/containerAppsEnvironment.bicep' = {
  name: 'containerAppsEnvironment'
  params: {
    location: location
    namePrefix: namePrefix
    logAnalyticsCustomerId: observability.outputs.logAnalyticsCustomerId
    logAnalyticsSharedKey: observability.outputs.logAnalyticsSharedKey
  }
}

module containerApp 'modules/containerApp.bicep' = {
  name: 'containerApp'
  params: {
    location: location
    namePrefix: namePrefix
    containerAppsEnvironmentId: containerAppsEnvironment.outputs.environmentId
    containerRegistryLoginServer: containerRegistry.outputs.loginServer
    containerRegistryName: split(containerRegistry.outputs.loginServer, '.')[0]
    keyVaultName: keyVault.outputs.keyVaultName
    dbConnectionSecretUri: keyVault.outputs.dbConnectionSecretUri
    jwtSecretUri: keyVault.outputs.jwtSecretUri
    appInsightsConnectionString: observability.outputs.connectionString
    corsAllowedOrigins: corsAllowedOrigin
  }
}

module staticWebApp 'modules/staticWebApp.bicep' = {
  name: 'staticWebApp'
  params: {
    location: staticWebAppLocation
    namePrefix: namePrefix
    skuName: staticWebAppSku
  }
}

output apiHostname string = containerApp.outputs.defaultHostName
output apiAppName string = containerApp.outputs.appName
output staticWebAppHostname string = staticWebApp.outputs.defaultHostname
output staticWebAppName string = staticWebApp.outputs.staticSiteName
output containerRegistryLoginServer string = containerRegistry.outputs.loginServer
output keyVaultName string = keyVault.outputs.keyVaultName
