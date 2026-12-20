[CmdletBinding()]
param(
    [string]$Repository = "NacreCraftDev/NacreCraft",
    [string]$Workflow = "native.yml",
    [string]$Ref = "main",
    [string]$OutputRoot = "",
    [string[]]$ExcludeRid = @(),
    [long]$RunId = 0,
    [switch]$NoTrigger,
    [int]$PollSeconds = 10,
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = "Stop"
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $PSScriptRoot "out"
}

$targets = [ordered]@{
    "win-x64"    = "nacrecraft_native.dll"
    "linux-x64"  = "libnacrecraft_native.so"
    "linux-arm64" = "libnacrecraft_native.so"
    "osx-x64"    = "libnacrecraft_native.dylib"
    "osx-arm64"  = "libnacrecraft_native.dylib"
}

function Invoke-Gh {
    param([Parameter(Mandatory)][string[]]$Arguments)
    $output = & gh @Arguments 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "gh $($Arguments -join ' ') failed (exit $LASTEXITCODE):`n$($output -join "`n")"
    }
    return ($output | Out-String).Trim()
}

function Get-Runs {
    $json = Invoke-Gh @("run", "list", "--repo", $Repository, "--workflow", $Workflow, "--branch", $Ref, "--limit", "20", "--json", "databaseId,status,conclusion,event,createdAt,headSha")
    if ([string]::IsNullOrWhiteSpace($json)) { return }
    $parsed = $json | ConvertFrom-Json
    foreach ($item in @($parsed)) {
        Write-Output $item
    }
}

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    throw "GitHub CLI (gh) was not found in PATH."
}

if ($RunId -eq 0) {
    if ($NoTrigger) {
        $runs = @(Get-Runs)
        $latest = $runs | Where-Object { $_.event -eq "workflow_dispatch" } | Sort-Object databaseId -Descending | Select-Object -First 1
        if ($null -eq $latest) {
            throw "No workflow_dispatch run was found for $Workflow on $Ref."
        }
        $RunId = [long]$latest.databaseId
    }
    else {
        $before = @{}
        foreach ($existingRun in @(Get-Runs)) {
            $before[[long]$existingRun.databaseId] = $true
        }
        $triggerOutput = Invoke-Gh @("workflow", "run", $Workflow, "--repo", $Repository, "--ref", $Ref)
        if ($triggerOutput -match "actions/runs/(\d+)") {
            $RunId = [long]$Matches[1]
        }
        else {
            $deadline = (Get-Date).AddMinutes(2)
            while ($RunId -eq 0 -and (Get-Date) -lt $deadline) {
                Start-Sleep -Seconds 3
                $runs = @(Get-Runs)
                $newRun = $runs | Where-Object { $_.event -eq "workflow_dispatch" -and -not $before.ContainsKey([long]$_.databaseId) } | Sort-Object databaseId -Descending | Select-Object -First 1
                if ($null -ne $newRun) {
                    $RunId = [long]$newRun.databaseId
                }
            }
            if ($RunId -eq 0) {
                throw "The triggered workflow run was not found."
            }
        }
    }
}

Write-Host "Waiting for workflow run $RunId ..."
$deadline = (Get-Date).AddMinutes($TimeoutMinutes)
$status = ""
$conclusion = ""
while ($true) {
    $viewJson = Invoke-Gh @("run", "view", "$RunId", "--repo", $Repository, "--json", "status,conclusion,url,headSha")
    $view = $viewJson | ConvertFrom-Json
    $status = $view.status
    $conclusion = $view.conclusion
    Write-Host "  status=$status conclusion=$conclusion"
    if ($status -eq "completed") { break }
    if ((Get-Date) -ge $deadline) {
        throw "Timed out waiting for workflow run $RunId ($($view.url))."
    }
    Start-Sleep -Seconds $PollSeconds
}

if ($conclusion -ne "success") {
    $failed = ""
    try {
        $failed = Invoke-Gh @("run", "view", "$RunId", "--repo", $Repository, "--log-failed")
    }
    catch {
        $failed = $_.Exception.Message
    }
    $tail = ($failed -split "`n" | Select-Object -Last 120) -join "`n"
    throw "Workflow run $RunId failed with conclusion '$conclusion': $($view.url)`n$tail"
}

$tempRoot = Join-Path $env:TEMP ("ncn-native-artifacts-" + $RunId)
if (Test-Path -LiteralPath $tempRoot) {
    Remove-Item -LiteralPath $tempRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $tempRoot -Force | Out-Null

try {
    Write-Host "Downloading artifacts from run $RunId ..."
    $downloadOutput = & gh run download "$RunId" --repo $Repository --dir $tempRoot --pattern "native-*" 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "gh run download failed: $($downloadOutput -join "`n")"
    }

    New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null
    foreach ($rid in $targets.Keys) {
        if ($ExcludeRid -contains $rid) {
            Write-Host ("  {0,-12} skipped (excluded)" -f $rid)
            continue
        }
        $fileName = $targets[$rid]
        $artifactName = "native-$rid"
        $candidates = @(Get-ChildItem -LiteralPath $tempRoot -Recurse -File -Filter $fileName |
            Where-Object { $_.FullName -match "[\\/]([^\\/]*)$([regex]::Escape($artifactName))[\\/]" })
        if ($candidates.Count -eq 0) {
            $candidates = @(Get-ChildItem -LiteralPath $tempRoot -Recurse -File -Filter $fileName |
                Where-Object { $_.FullName -like "*$artifactName*" })
        }
        if ($candidates.Count -eq 0) {
            throw "Artifact $artifactName in run $RunId does not contain $fileName."
        }
        $source = $candidates[0]
        if ($source.Length -le 0) {
            throw "Downloaded $artifactName/$fileName is empty."
        }
        $destinationDirectory = Join-Path $OutputRoot $rid
        New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
        $destination = Join-Path $destinationDirectory $fileName
        Copy-Item -LiteralPath $source.FullName -Destination $destination -Force
        $hash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash.Substring(0, 16)
        Write-Host ("  {0,-12} {1} ({2} bytes, sha256 {3}...)" -f $rid, $fileName, (Get-Item -LiteralPath $destination).Length, $hash)
    }
}
finally {
    if (Test-Path -LiteralPath $tempRoot) {
        Remove-Item -LiteralPath $tempRoot -Recurse -Force
    }
}

Write-Host "Native binaries updated under $OutputRoot from workflow run $RunId."
