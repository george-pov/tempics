targetScope = 'resourceGroup'

param storageName string
param templateStorageName string
param imageContainerName string
param assetContainerName string
param principalId string

resource storage 'Microsoft.Storage/storageAccounts@2025-08-01' existing = {
  name: storageName
}

resource templateStorage 'Microsoft.Storage/storageAccounts@2025-08-01' existing = {
  name: templateStorageName
}

resource appBlobService 'Microsoft.Storage/storageAccounts/blobServices@2025-08-01' existing = {
  parent: templateStorage
  name: 'default'
}

resource generatedImages 'Microsoft.Storage/storageAccounts/blobServices/containers@2025-08-01' existing = {
  parent: appBlobService
  name: imageContainerName
}

resource templateAssets 'Microsoft.Storage/storageAccounts/blobServices/containers@2025-08-01' existing = {
  parent: appBlobService
  name: assetContainerName
}

var blobOwnerRoleId = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  'b7e6dc6d-f1e8-4753-8033-0f276bb0955b'
)
var tableWriterRoleId = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  '0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3'
)
var blobWriterRoleId = subscriptionResourceId(
  'Microsoft.Authorization/roleDefinitions',
  'ba92f5b4-2d11-453d-a403-e96b0029c9fe'
)

// Host blobs and deployment packages share this account. Blob Data Owner
// covers both; a second Blob Data Contributor grant would be redundant.
resource hostBlobAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(storage.id, principalId, blobOwnerRoleId)
  scope: storage
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: blobOwnerRoleId
  }
}

// The Functions host persists diagnostic events in its own storage tables.
resource hostTableAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(storage.id, principalId, tableWriterRoleId)
  scope: storage
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: tableWriterRoleId
  }
}

// Templates and image metadata share the application-data account.
resource templateTableAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(templateStorage.id, principalId, tableWriterRoleId)
  scope: templateStorage
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: tableWriterRoleId
  }
}

resource imageBlobAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(generatedImages.id, principalId, blobWriterRoleId)
  scope: generatedImages
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: blobWriterRoleId
  }
}

resource assetBlobAccess 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(templateAssets.id, principalId, blobWriterRoleId)
  scope: templateAssets
  properties: {
    principalId: principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: blobWriterRoleId
  }
}
