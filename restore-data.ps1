[CmdletBinding(SupportsShouldProcess = $true)]
param()

$ErrorActionPreference = 'Stop'
$sourceFile = Join-Path $PSScriptRoot 'data/exams.json'
$sourceBackup = $sourceFile + '.bak'
$snapshot = Get-Content -LiteralPath $sourceFile -Raw -Encoding UTF8 | ConvertFrom-Json
if ($snapshot.Version -ne 1 -or $null -eq $snapshot.Exams -or $null -eq $snapshot.Preferences) {
    throw 'The bundled exam configuration is invalid.'
}

$publishedNames = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'dist') -Filter '*.exe' -File |
    ForEach-Object { $_.BaseName })
$running = @(Get-Process -ErrorAction SilentlyContinue | Where-Object {
    $_.ProcessName -eq 'ExamCountdown' -or $_.ProcessName -in $publishedNames
})
if ($running.Count -gt 0 -and -not $WhatIfPreference) {
    throw 'Exit the countdown application from its tray menu before restoring data.'
}

$targetDirectory = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'ExamCountdown'
$targetFile = Join-Path $targetDirectory 'exams.json'
if ($PSCmdlet.ShouldProcess($targetFile, 'Back up existing configuration and restore bundled exam data')) {
    New-Item -ItemType Directory -Path $targetDirectory -Force | Out-Null
    $existingFiles = @($targetFile, ($targetFile + '.bak')) | Where-Object { Test-Path -LiteralPath $_ }
    if ($existingFiles.Count -gt 0) {
        $backupDirectory = Join-Path $targetDirectory ('before-restore-' + [DateTime]::Now.ToString('yyyyMMdd-HHmmss-fffffff'))
        New-Item -ItemType Directory -Path $backupDirectory | Out-Null
        foreach ($existingFile in $existingFiles) {
            Copy-Item -LiteralPath $existingFile -Destination $backupDirectory
        }
        Write-Output "Previous configuration backed up to: $backupDirectory"
    }
    Copy-Item -LiteralPath $sourceFile -Destination $targetFile -Force
    if (Test-Path -LiteralPath $sourceBackup) {
        Copy-Item -LiteralPath $sourceBackup -Destination ($targetFile + '.bak') -Force
    }
    Write-Output "Restored $(@($snapshot.Exams).Count) exams to: $targetFile"
    Write-Output 'Start the EXE. To enable startup on this computer, save the option in application settings.'
}
