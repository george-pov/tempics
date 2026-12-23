using './main.bicep'

param location = 'westus2'
param environmentName = 'prod'
param resourceGroupName = 'rg-tempics-prod'
param functionAppName = 'func-tempics-api-prod'
param functionPlanName = 'asp-tempics-api-prod'
param storageName = 'sttempicsfuncprod'
param uiStorageName = 'sttempicsuiprod'
param templateStorageName = 'sttempicstplprod'
param insightsName = 'appi-tempics-api-prod'
param workspaceName = 'log-tempics-prod'
param maxInstances = 10
param instanceMemoryMb = 2048
param auth = json(readEnvironmentVariable('TP_API_AUTH_JSON'))
