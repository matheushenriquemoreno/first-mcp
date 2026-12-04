# Executa o MCP Inspector com o fallback de DNS IPv6 (scripts/node-dns-ipv6.cjs).
# Use quando o Inspector falhar com "Version negotiation probe failed: fetch failed"
# e o DNS da rede devolver apenas AAAA para o host do servidor MCP.
#
# Uso: .\scripts\inspector-local.ps1

$ErrorActionPreference = 'Stop'

$shim = (Join-Path $PSScriptRoot 'node-dns-ipv6.cjs') -replace '\\', '/'
$env:NODE_OPTIONS = if ($env:NODE_OPTIONS) {
    "$env:NODE_OPTIONS --require $shim"
} else {
    "--require $shim"
}

npx --yes @modelcontextprotocol/inspector @args
exit $LASTEXITCODE
