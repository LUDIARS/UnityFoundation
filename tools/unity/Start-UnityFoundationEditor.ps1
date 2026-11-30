[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$Utf8NoBom = [System.Text.UTF8Encoding]::new($false)
[Console]::InputEncoding = $Utf8NoBom
[Console]::OutputEncoding = $Utf8NoBom
$OutputEncoding = $Utf8NoBom

function Resolve-UnityEditorPath {
    param([Parameter(Mandatory = $true)][string] $Version)

    $roots = [System.Collections.Generic.List[string]]::new()
    if (-not [string]::IsNullOrWhiteSpace($env:UNITY_HUB_EDITOR_ROOT)) {
        $roots.Add($env:UNITY_HUB_EDITOR_ROOT)
    }
    if (-not [string]::IsNullOrWhiteSpace($env:APPDATA)) {
        $secondaryPathFile = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
        if (Test-Path -LiteralPath $secondaryPathFile -PathType Leaf) {
            try {
                $secondaryRoot = Get-Content -LiteralPath $secondaryPathFile -Raw -Encoding UTF8 | ConvertFrom-Json
                if ($secondaryRoot -is [string] -and -not [string]::IsNullOrWhiteSpace($secondaryRoot)) {
                    $roots.Add($secondaryRoot)
                }
            }
            catch {
                Write-Warning 'Unity Hub secondary install configuration could not be read. Checking the other editor locations.'
            }
        }
    }
    $roots.Add((Join-Path $env:ProgramFiles 'Unity\Hub\Editor'))

    foreach ($root in $roots | Select-Object -Unique) {
        $candidate = Join-Path $root (Join-Path $Version 'Editor\Unity.exe')
        if (Test-Path -LiteralPath $candidate -PathType Leaf) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }
    throw "Unity Editor $Version was not found in the registered Unity Hub locations."
}

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if ($env:UNITYFOUNDATION_EXCUBITOR_EDITOR -ne '1') {
    throw 'UnityFoundation Editor may only be started through its Excubitor service.'
}
if ([string]::IsNullOrWhiteSpace($env:UNITYFOUNDATION_CANONICAL_PROJECT)) {
    throw 'Excubitor did not provide the canonical UnityFoundation path.'
}
$canonicalRoot = [System.IO.Path]::GetFullPath($env:UNITYFOUNDATION_CANONICAL_PROJECT)
if (-not [string]::Equals($repoRoot, $canonicalRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
    -not (Test-Path -LiteralPath (Join-Path $repoRoot '.git') -PathType Container)) {
    throw 'UnityFoundation Editor must run from the canonical checkout, not a worktree or copy.'
}

$projectRoot = Join-Path $repoRoot 'unity'
$versionFile = Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt'
$versionText = Get-Content -LiteralPath $versionFile -Raw -Encoding UTF8
$versionMatch = [regex]::Match($versionText, '(?m)^m_EditorVersion:[ \t]*([0-9]+\.[0-9]+\.[0-9]+(?:[A-Za-z][0-9]+)+)[ \t]*\r?$')
if (-not $versionMatch.Success) {
    throw 'A valid Unity version could not be read from unity/ProjectSettings/ProjectVersion.txt.'
}

$unityEditor = Resolve-UnityEditorPath -Version $versionMatch.Groups[1].Value
$logDirectory = Join-Path $projectRoot 'Logs'
New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
# Start-Process joins ArgumentList entries without quoting them.
$logPath = Join-Path $logDirectory 'UnityFoundationEditor.log'
$arguments = '-projectPath "{0}" -logFile "{1}"' -f $projectRoot, $logPath
$process = Start-Process -FilePath $unityEditor -ArgumentList $arguments -WorkingDirectory $projectRoot -PassThru
if ($null -eq $process) {
    throw 'Unity Editor process could not be created.'
}
try {
    $process.WaitForExit()
    exit $process.ExitCode
}
finally {
    $process.Dispose()
}
