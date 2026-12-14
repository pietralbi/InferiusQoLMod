# Backward-compatible entry point; the audit now covers every implemented submod.
param([switch]$BelowZero)
& (Join-Path $PSScriptRoot 'Localization.Tests.ps1') -BelowZero:$BelowZero
