#Requires -Version 7.0
[CmdletBinding()]
param(
  [string]$Path = (Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts/test-results/Crucible.Core.Tests.trx')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$file = Get-Item -LiteralPath $Path
if ($file.PSIsContainer -or $file.Length -eq 0) {
  throw "Expected a nonempty TRX file: $Path"
}

$settings = [System.Xml.XmlReaderSettings]::new()
$settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
$settings.XmlResolver = $null
$reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
$report = [System.Xml.XmlDocument]::new()
try {
  $report.Load($reader)
} finally {
  $reader.Dispose()
}

$namespaces = [System.Xml.XmlNamespaceManager]::new($report.NameTable)
$namespaces.AddNamespace('t', 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
$counters = $report.SelectSingleNode('/t:TestRun/t:ResultSummary/t:Counters', $namespaces)
if ($null -eq $counters) { throw 'TRX result counters are missing.' }
$total = [int]$counters.GetAttribute('total')
$executed = [int]$counters.GetAttribute('executed')
$results = $report.SelectNodes('/t:TestRun/t:Results/t:UnitTestResult', $namespaces)
if ($total -lt 1 -or $executed -lt 1 -or $results.Count -ne $executed -or $executed -gt $total) {
  throw 'TRX must contain at least one executed test with matching results.'
}

# A valid failing report is still uploaded; the test step owns its failure exit code.
Write-Output "TRX verified: total=$total, executed=$executed, passed=$($counters.GetAttribute('passed')), failed=$($counters.GetAttribute('failed'))."
