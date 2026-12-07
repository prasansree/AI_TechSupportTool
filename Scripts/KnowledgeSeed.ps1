# Loads every Scripts\KnowledgeDocs\*.md file into the RAG knowledge base through the API.
# The API chunks and embeds each document (needs Ollama running), so this cannot be done in plain SQL.
# Safe to run repeatedly: documents whose name already exists are skipped.
param(
    [string]$ApiUrl = 'http://localhost:8080',
    [string]$UploadedBy = 'seed-script'
)

$ErrorActionPreference = 'Stop'
$existing = (Invoke-RestMethod "$ApiUrl/api/knowledge").documentName

Get-ChildItem (Join-Path $PSScriptRoot 'KnowledgeDocs') -Filter *.md | ForEach-Object {
    $name = $_.BaseName
    if ($existing -contains $name) {
        Write-Host "skip   $name (already loaded)"
        return
    }
    $type = if ($name -match '^E\d') { 'Error Guide' } else { 'Reference' }
    $body = @{
        documentName = $name
        documentType = $type
        uploadedBy   = $UploadedBy
        content      = [IO.File]::ReadAllText($_.FullName)
    } | ConvertTo-Json
    $result = Invoke-RestMethod "$ApiUrl/api/knowledge" -Method Post -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($body))
    Write-Host "loaded $name ($($result.chunkCount) chunks)"
}
