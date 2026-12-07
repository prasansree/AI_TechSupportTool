<#
.SYNOPSIS
  Deploys the frontend, backend API and PostgreSQL (pgvector) to Azure.
  Resources: Container Registry, PostgreSQL Flexible Server, Container Apps (web + web-api),
  and the AI provider: Azure AI Foundry (default, existing resource) or Azure OpenAI (created by the script).

.EXAMPLE
  ./Deploy/deploy-azure.ps1 -PgPassword (Read-Host -AsSecureString "DB admin password")

  Safe to re-run: existing resources are reused and the images/apps are updated.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [securestring] $PgPassword,
    [string] $ResourceGroup = 'rg-techsupport',
    [string] $Location = 'eastus',
    [string] $PgAdminUser = 'pgadmin',
    [string] $DatabaseName = 'warehousesystem',
    # Makes globally unique names (registry, server, OpenAI) repeatable. Defaults to part of the subscription id.
    [string] $Suffix,
    [ValidateSet('AzureFoundry', 'AzureOpenAI', 'Ollama')] [string] $AiProvider = 'AzureFoundry',
    # AzureFoundry: existing Foundry resource. Without an API key the app uses its managed identity.
    [string] $FoundryEndpoint = 'https://prsu9165-2325-resource.services.ai.azure.com/openai/v1',
    [string] $FoundryChatDeployment = 'Phi-4-mini-instruct',
    [string] $FoundryEmbeddingDeployment = 'text-embedding-3-small',
    [securestring] $FoundryApiKey,
    # AzureOpenAI only: creates the resource and model deployments.
    [bool] $DeployOpenAI = $true,
    [string] $ChatModel = 'gpt-4o-mini',
    [string] $ChatModelVersion = '2024-07-18',
    [string] $EmbeddingModel = 'text-embedding-3-small',
    [string] $EmbeddingModelVersion = '1',
    [string] $ImageTag = (Get-Date -Format 'yyyyMMddHHmmss')
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

# Runs az and stops the script on failure (native commands do not honour $ErrorActionPreference).
function Az {
    $output = & az @args
    if ($LASTEXITCODE -ne 0) { throw "az $($args -join ' ') failed (exit $LASTEXITCODE)" }
    $output
}

$plainPassword = [System.Net.NetworkCredential]::new('', $PgPassword).Password

Az account show -o none
$subscriptionId = Az account show --query id -o tsv
if (-not $Suffix) { $Suffix = $subscriptionId.Replace('-', '').Substring(0, 6) }

$acrName = "techsupportacr$Suffix"
$pgName = "techsupport-pg-$Suffix"
$aoaiName = "techsupport-aoai-$Suffix"
$envName = 'techsupport-env'
$pgHost = "$pgName.postgres.database.azure.com"

Write-Host "== Registering providers and CLI extension"
foreach ($ns in 'Microsoft.App', 'Microsoft.OperationalInsights', 'Microsoft.ContainerRegistry',
                'Microsoft.DBforPostgreSQL', 'Microsoft.CognitiveServices') {
    Az provider register --namespace $ns -o none
}
Az extension add --name containerapp --upgrade -o none

Write-Host "== Resource group"
Az group create -n $ResourceGroup -l $Location -o none

Write-Host "== Container Registry"
if (-not (Az acr list -g $ResourceGroup --query "[?name=='$acrName'].name" -o tsv)) {
    Az acr create -g $ResourceGroup -n $acrName --sku Basic --admin-enabled true -o none
}

Write-Host "== PostgreSQL Flexible Server (this takes a few minutes)"
if (-not (Az postgres flexible-server list -g $ResourceGroup --query "[?name=='$pgName'].name" -o tsv)) {
    Az postgres flexible-server create -g $ResourceGroup -n $pgName -l $Location `
        --admin-user $PgAdminUser --admin-password $plainPassword `
        --sku-name Standard_B1ms --tier Burstable --version 16 --storage-size 32 `
        --database-name $DatabaseName --public-access 0.0.0.0 --yes -o none
}
# pgvector must be allow-listed before the migration runs CREATE EXTENSION vector.
Az postgres flexible-server parameter set -g $ResourceGroup --server-name $pgName `
    --name azure.extensions --value vector -o none

Write-Host "== Applying EF migrations (schema, pgvector, HNSW index)"
$myIp = (Invoke-RestMethod -Uri 'https://api.ipify.org').Trim()
Az postgres flexible-server firewall-rule create -g $ResourceGroup -n $pgName `
    --rule-name deploy-client --start-ip-address $myIp --end-ip-address $myIp -o none
try {
    $env:ConnectionStrings__WarehouseDatabase =
        "Host=$pgHost;Port=5432;Database=$DatabaseName;Username=$PgAdminUser;SSL Mode=Require"
    $env:Postgres__Password = $plainPassword
    Push-Location $root
    try {
        dotnet tool restore
        if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed' }
        dotnet ef database update --project Backend\TechSupportApi
        if ($LASTEXITCODE -ne 0) { throw 'dotnet ef database update failed' }
    }
    finally { Pop-Location }
}
finally {
    Remove-Item Env:\ConnectionStrings__WarehouseDatabase, Env:\Postgres__Password -ErrorAction SilentlyContinue
    Az postgres flexible-server firewall-rule delete -g $ResourceGroup -n $pgName --rule-name deploy-client --yes -o none
}

Write-Host "== Building images in ACR"
Az acr build -r $acrName -t "api:$ImageTag" (Join-Path $root 'Backend\TechSupportApi')
Az acr build -r $acrName -t "web:$ImageTag" (Join-Path $root 'Frontend')

$aiVars = @('Ai__Provider=Ollama')
$aiSecrets = @()
if ($AiProvider -eq 'AzureFoundry') {
    $aiVars = @(
        'Ai__Provider=AzureFoundry',
        "Ai__AzureFoundry__Endpoint=$FoundryEndpoint",
        "Ai__AzureFoundry__ChatDeployment=$FoundryChatDeployment",
        "Ai__AzureFoundry__EmbeddingDeployment=$FoundryEmbeddingDeployment"
    )
    if ($FoundryApiKey) {
        $foundryKey = [System.Net.NetworkCredential]::new('', $FoundryApiKey).Password
        $aiSecrets = @("foundrykey=$foundryKey")
        $aiVars += 'Ai__AzureFoundry__ApiKey=secretref:foundrykey'
    }
}
elseif ($AiProvider -eq 'AzureOpenAI' -and $DeployOpenAI) {
    Write-Host "== Azure OpenAI"
    if (-not (Az cognitiveservices account list -g $ResourceGroup --query "[?name=='$aoaiName'].name" -o tsv)) {
        Az cognitiveservices account create -g $ResourceGroup -n $aoaiName -l $Location `
            --kind OpenAI --sku S0 --custom-domain $aoaiName --yes -o none
    }
    foreach ($m in @(@($ChatModel, $ChatModelVersion), @($EmbeddingModel, $EmbeddingModelVersion))) {
        if (-not (Az cognitiveservices account deployment list -g $ResourceGroup -n $aoaiName `
                --query "[?name=='$($m[0])'].name" -o tsv)) {
            Az cognitiveservices account deployment create -g $ResourceGroup -n $aoaiName `
                --deployment-name $m[0] --model-name $m[0] --model-version $m[1] --model-format OpenAI `
                --sku-name GlobalStandard --sku-capacity 10 -o none
        }
    }
    $aoaiEndpoint = Az cognitiveservices account show -g $ResourceGroup -n $aoaiName --query properties.endpoint -o tsv
    $aoaiKey = Az cognitiveservices account keys list -g $ResourceGroup -n $aoaiName --query key1 -o tsv
    $aiSecrets = @("aoaikey=$aoaiKey")
    $aiVars = @(
        'Ai__Provider=AzureOpenAI',
        "Ai__AzureOpenAI__Endpoint=$aoaiEndpoint",
        'Ai__AzureOpenAI__ApiKey=secretref:aoaikey',
        "Ai__AzureOpenAI__ChatDeployment=$ChatModel",
        "Ai__AzureOpenAI__EmbeddingDeployment=$EmbeddingModel"
    )
}
else {
    Write-Warning 'No Azure AI provider deployed: the chat assistant will not work (Ollama is not deployed).'
}

Write-Host "== Container Apps environment"
if (-not (Az containerapp env list -g $ResourceGroup --query "[?name=='$envName'].name" -o tsv)) {
    Az containerapp env create -g $ResourceGroup -n $envName -l $Location -o none
}

$acrServer = "$acrName.azurecr.io"
$acrUser = Az acr credential show -n $acrName --query username -o tsv
$acrPass = Az acr credential show -n $acrName --query "passwords[0].value" -o tsv

function Publish-App([string] $Name, [string[]] $CreateArgs, [string[]] $UpdateArgs) {
    $exists = Az containerapp list -g $ResourceGroup --query "[?name=='$Name'].name" -o tsv
    if ($exists) { Az containerapp update -g $ResourceGroup -n $Name @UpdateArgs -o none }
    else { Az containerapp create -g $ResourceGroup -n $Name --environment $envName @CreateArgs -o none }
}

Write-Host "== Backend (internal only)"
$apiEnv = @(
    'ASPNETCORE_HTTP_PORTS=8080',
    "ConnectionStrings__WarehouseDatabase=Host=$pgHost;Port=5432;Database=$DatabaseName;Username=$PgAdminUser;SSL Mode=Require",
    'Postgres__Password=secretref:pgpass'
) + $aiVars
$apiImage = "$acrServer/api:$ImageTag"
Publish-App 'web-api' `
    -CreateArgs (@('--image', $apiImage, '--registry-server', $acrServer, '--registry-username', $acrUser,
        '--registry-password', $acrPass, '--ingress', 'internal', '--target-port', '8080',
        '--allow-insecure', 'true', '--min-replicas', '1', '--max-replicas', '2',
        '--secrets', "pgpass=$plainPassword") + $aiSecrets + @('--env-vars') + $apiEnv) `
    -UpdateArgs (@('--image', $apiImage, '--set-env-vars') + $apiEnv)
# Secrets are set separately so re-runs also pick up a changed DB password or OpenAI key.
Az containerapp secret set -g $ResourceGroup -n web-api --secrets "pgpass=$plainPassword" @aiSecrets -o none

if ($AiProvider -eq 'AzureFoundry' -and -not $FoundryApiKey) {
    $principalId = Az containerapp identity assign -g $ResourceGroup -n web-api --system-assigned --query principalId -o tsv
    Write-Warning ("No -FoundryApiKey given: web-api uses its managed identity. Grant it the 'Azure AI User' role on the " +
        "Foundry resource, e.g. az role assignment create --assignee $principalId --role 'Azure AI User' --scope <foundry-resource-id>")
}

Write-Host "== Frontend (public)"
$webImage = "$acrServer/web:$ImageTag"
$webEnv = @('BACKEND_URL=http://web-api')
Publish-App 'web' `
    -CreateArgs (@('--image', $webImage, '--registry-server', $acrServer, '--registry-username', $acrUser,
        '--registry-password', $acrPass, '--ingress', 'external', '--target-port', '80',
        '--min-replicas', '1', '--max-replicas', '2', '--env-vars') + $webEnv) `
    -UpdateArgs (@('--image', $webImage, '--set-env-vars') + $webEnv)

$fqdn = Az containerapp show -g $ResourceGroup -n web --query properties.configuration.ingress.fqdn -o tsv
Write-Host ""
Write-Host "Deployed: https://$fqdn"
Write-Host "Logs:     az containerapp logs show -g $ResourceGroup -n web-api --follow"
Write-Host "Cleanup:  az group delete -n $ResourceGroup --yes --no-wait"
