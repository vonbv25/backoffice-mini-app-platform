@description('Short lowercase/hyphenated name used to prefix POC resources.')
param namePrefix string = 'backoffice-poc'

@description('Azure region for the POC resources.')
param location string = resourceGroup().location

var cleanPrefix = take(replace(toLower(namePrefix), '-', ''), 12)
var suffix = take(uniqueString(resourceGroup().id, namePrefix), 8)
var acrName = take('${cleanPrefix}acr${suffix}', 50)
var storageName = take('${cleanPrefix}st${suffix}', 24)
var logAnalyticsName = '${namePrefix}-logs'
var containerAppsEnvironmentName = '${namePrefix}-cae'
var platformApiName = '${namePrefix}-platform-api'
var procurementApiName = '${namePrefix}-procurement-api'
var documentTrackingApiName = '${namePrefix}-document-tracking-api'
var placeholderImage = 'mcr.microsoft.com/dotnet/samples:aspnetapp'

resource acr 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: acrName
  location: location
  sku: {
    name: 'Basic'
  }
  properties: {
    adminUserEnabled: true
  }
}

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: logAnalyticsName
  location: location
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: 30
  }
}

resource containerAppsEnvironment 'Microsoft.App/managedEnvironments@2024-03-01' = {
  name: containerAppsEnvironmentName
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logAnalytics.properties.customerId
        sharedKey: logAnalytics.listKeys().primarySharedKey
      }
    }
  }
}

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageName
  location: location
  sku: {
    name: 'Standard_LRS'
  }
  kind: 'StorageV2'
  properties: {
    allowBlobPublicAccess: true
    minimumTlsVersion: 'TLS1_2'
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
  properties: {
    staticWebsite: {
      enabled: true
      indexDocument: 'platform/index.html'
      error404Document: 'platform/index.html'
    }
  }
}

resource platformApi 'Microsoft.App/containerApps@2024-03-01' = {
  name: platformApiName
  location: location
  properties: {
    managedEnvironmentId: containerAppsEnvironment.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'platform-api'
          image: placeholderImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
}

resource procurementApi 'Microsoft.App/containerApps@2024-03-01' = {
  name: procurementApiName
  location: location
  properties: {
    managedEnvironmentId: containerAppsEnvironment.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'procurement-api'
          image: placeholderImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
}

resource documentTrackingApi 'Microsoft.App/containerApps@2024-03-01' = {
  name: documentTrackingApiName
  location: location
  properties: {
    managedEnvironmentId: containerAppsEnvironment.id
    configuration: {
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        transport: 'auto'
        allowInsecure: false
      }
    }
    template: {
      containers: [
        {
          name: 'document-tracking-api'
          image: placeholderImage
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
        }
      ]
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
}

output acrName string = acr.name
output acrLoginServer string = acr.properties.loginServer
output storageAccountName string = storage.name
output staticWebsiteUrl string = storage.properties.primaryEndpoints.web
output platformApiName string = platformApi.name
output platformApiUrl string = 'https://${platformApi.properties.configuration.ingress.fqdn}'
output procurementApiName string = procurementApi.name
output procurementApiUrl string = 'https://${procurementApi.properties.configuration.ingress.fqdn}'
output documentTrackingApiName string = documentTrackingApi.name
output documentTrackingApiUrl string = 'https://${documentTrackingApi.properties.configuration.ingress.fqdn}'
