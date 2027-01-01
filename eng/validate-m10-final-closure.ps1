# P6: M10 can be called closed only when every prerequisite of document 126 is recorded and still true.
param([string]$RepositoryRoot = (Split-Path -Parent $PSScriptRoot))

$ErrorActionPreference = 'Stop'
function Require([bool]$Condition, [string]$Message) { if (-not $Condition) { throw "M10 final closure validation failed: $Message" } }
function Read-Json([string]$Path) { [System.IO.File]::ReadAllText((Join-Path $RepositoryRoot $Path)) | ConvertFrom-Json }
$sha = [System.Security.Cryptography.SHA256]::Create()
function Get-Hash([byte[]]$Bytes) { ([System.BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace('-', '') }
function Get-FileSha([string]$Path) { Get-Hash ([System.IO.File]::ReadAllBytes((Join-Path $RepositoryRoot $Path))) }

$record = Read-Json 'eng/m10-final-closure-record.json'
$contract = Read-Json 'eng/m10-final-campaign124-contract.json'

# The simulator and its tests are the ones that passed P5.
foreach ($directory in 'src', 'tests') {
    $base = Join-Path $RepositoryRoot $directory
    [string[]]$files = @(Get-ChildItem -LiteralPath $base -Recurse -File |
        ForEach-Object { $directory + $_.FullName.Substring($base.Length).Replace('\', '/') } |
        Where-Object { $_ -notmatch '/(bin|obj)/' })
    [Array]::Sort($files, [System.StringComparer]::Ordinal)
    $text = New-Object System.Text.StringBuilder
    foreach ($file in $files) { [void]$text.Append($file + '|' + (Get-FileSha $file) + "`n") }
    $pinned = $contract.unchanged_baseline.$directory
    Require ($files.Count -eq $pinned.file_count) "$directory has $($files.Count) files, P5 had $($pinned.file_count)."
    Require ((Get-Hash ([System.Text.Encoding]::UTF8.GetBytes($text.ToString()))) -eq $pinned.tree_sha256) "$directory differs from the version qualified by P5."
}

# P5 evidence.
$returned = Read-Json 'eng/m10-final-campaign124-returned.json'
Require ((Get-FileSha 'eng/m10-final-campaign124-contract.json') -eq $returned.contract_sha256) 'P5 contract changed.'
Require ((Get-FileSha 'eng/frozen-evidence/m10-final-campaign124/manifest.json') -eq $returned.manifest_sha256) 'P5 manifest changed.'
Require ($record.long.outcome -eq 'PASS' -and $record.long.review -eq 'eng/contracts/m10-final-campaign125-review.md') 'P5 outcome or review missing.'

# Cumulative gate, continuous integration and operator interface.
Require ($record.cumulative.outcome -eq 'PASS' -and @($record.cumulative.parts | Where-Object { $_.exitCode -ne 0 }).Count -eq 0 -and @($record.cumulative.parts).Count -eq 23) 'cumulative gate not passed.'
Require ($record.ordinaryCi.conclusion -eq 'success') 'ordinary CI is not green.'
Require ((Read-Json 'eng/m10985-manual-acceptance-record.json').status -eq 'VALIDATED') 'M10.9.8.5 acceptance missing.'
Require (-not [string]::IsNullOrWhiteSpace($record.hmiVersion10.acceptedOn)) 'the user has not accepted the version 10 interface.'

# Matrix: only LONG-SOAK-01 changes.
$before = Read-Json 'eng/frozen-evidence/m10-final-vv-matrix-pre-long.json'
$matrix = Read-Json 'eng/m10-final-vv-matrix.json'
Require ($matrix.status -eq 'FINAL-M10-CLOSED' -and @($matrix.rows).Count -eq 27 -and @($before.rows).Count -eq 27) 'matrix not final.'
for ($i = 0; $i -lt 27; $i++) {
    $row = $matrix.rows[$i]
    if ($row.id -eq 'LONG-SOAK-01') {
        Require ($row.closure_status -eq 'PASSED-P5-124' -and $row.qualification_label -eq 'QUALIFIED') 'LONG-SOAK-01 not promoted.'
    }
    else {
        Require (($row | ConvertTo-Json -Depth 20 -Compress) -ceq ($before.rows[$i] | ConvertTo-Json -Depth 20 -Compress)) "row $($row.id) changed."
    }
    Require ("$($row.closure_status) $($row.qualification_label)" -notmatch 'PENDING|FAILED') "row $($row.id) still pending or failed."
}

# Documents agree.
Require ($record.m10Closed -eq $true -and $record.next -eq 'M11.1') 'closure record still open.'
foreach ($document in 'docs/PROJECT.md', 'docs/ROADMAP.md', 'eng/contracts/m10-closure126.md') {
    $content = [System.IO.File]::ReadAllText((Join-Path $RepositoryRoot $document))
    Require ($content.Contains('M10 chiuso') -and -not $content.Contains('M10 aperto')) "$document does not say that M10 is closed."
}

Write-Host 'm10-closed=True next=M11.1'
