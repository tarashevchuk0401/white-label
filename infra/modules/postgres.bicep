param location string
param namePrefix string
param administratorLogin string
@secure()
param administratorPassword string
param skuName string = 'Standard_B1ms'
param skuTier string = 'Burstable'
param databaseName string = 'whitelabel'

resource server 'Microsoft.DBforPostgreSQL/flexibleServers@2024-08-01' = {
  name: '${namePrefix}-pg'
  location: location
  sku: {
    name: skuName
    tier: skuTier
  }
  properties: {
    version: '17'
    administratorLogin: administratorLogin
    administratorLoginPassword: administratorPassword
    storage: { storageSizeGB: 32 }
    backup: { backupRetentionDays: 7, geoRedundantBackup: 'Disabled' }
    highAvailability: { mode: 'Disabled' }
  }
}

resource database 'Microsoft.DBforPostgreSQL/flexibleServers/databases@2024-08-01' = {
  parent: server
  name: databaseName
}

// Dev/starter default: allow Azure services (App Service outbound IPs vary and aren't static on
// the Basic/Standard tiers used here). Tighten to specific outbound IPs or VNet integration before
// handling real tenant data in production — see infra/README.md.
resource allowAzureServices 'Microsoft.DBforPostgreSQL/flexibleServers/firewallRules@2024-08-01' = {
  parent: server
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// Deliberately does NOT output a connection string: that would embed administratorPassword in
// plain text in the deployment history. Callers that need the full connection string (keyVault
// module) compose it themselves from this fqdn plus the same secure password param main.bicep
// already holds, so the secret only ever flows directly into Key Vault, never through an output.
output fqdn string = server.properties.fullyQualifiedDomainName
output databaseName string = databaseName
