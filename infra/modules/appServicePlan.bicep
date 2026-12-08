param location string
param namePrefix string
param skuName string = 'B1'

resource plan 'Microsoft.Web/serverfarms@2023-12-01' = {
  name: '${namePrefix}-plan'
  location: location
  kind: 'linux'
  sku: { name: skuName }
  properties: {
    reserved: true
  }
}

output planId string = plan.id
