param location string
param namePrefix string
param postgresConnectionString string
@secure()
param jwtSecret string

resource keyVault 'Microsoft.KeyVault/vaults@2023-07-01' = {
  name: '${namePrefix}-kv'
  location: location
  properties: {
    tenantId: subscription().tenantId
    sku: { family: 'A', name: 'standard' }
    enableRbacAuthorization: true
  }
}

resource dbConnectionSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'ConnectionStrings--Default'
  properties: { value: postgresConnectionString }
}

resource jwtSecretSecret 'Microsoft.KeyVault/vaults/secrets@2023-07-01' = {
  parent: keyVault
  name: 'Jwt--Secret'
  properties: { value: jwtSecret }
}

output keyVaultId string = keyVault.id
output keyVaultName string = keyVault.name
output dbConnectionSecretUri string = dbConnectionSecret.properties.secretUri
output jwtSecretUri string = jwtSecretSecret.properties.secretUri
