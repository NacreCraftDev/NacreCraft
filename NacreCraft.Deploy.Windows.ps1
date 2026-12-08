
param(
    [Parameter(Mandatory = $true)][string]$DepsPath,
    [Parameter(Mandatory = $true)][string]$Keep,
    [string]$KernelDirectoryName = "kernel",
    [string]$LibsDirectoryName = "libs"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# 不移动的 System 程序集
$SystemDllExcludeList = @(
    "System.Private.CoreLib.dll"
)

# JSON helpers

function Get-JsonProperty {
    param([AllowNull()][object]$Object, [string]$Name)

    if ($null -eq $Object) { return $null }

    if ($Object -is [System.Collections.IDictionary]) {
        if ($Object.Contains($Name)) { return $Object[$Name] }
        return $null
    }

    $property = $Object.PSObject.Properties[$Name]
    if ($null -ne $property) { return $property.Value }

    return $null
}

function Get-JsonPropertyNames {
    param([AllowNull()][object]$Object)

    if ($null -eq $Object) { return @() }

    if ($Object -is [System.Collections.IDictionary]) {
        return @($Object.Keys | ForEach-Object { [string]$_ })
    }

    return @($Object.PSObject.Properties | ForEach-Object { [string]$_.Name })
}

function Set-JsonProperty {
    param([object]$Object, [string]$Name, [object]$Value)

    if ($Object -is [System.Collections.IDictionary]) {
        $Object[$Name] = $Value
        return
    }

    $property = $Object.PSObject.Properties[$Name]

    if ($null -ne $property) {
        $property.Value = $Value
    }
    else {
        Add-Member -InputObject $Object -MemberType NoteProperty -Name $Name -Value $Value
    }
}

function Remove-JsonProperty {
    param([AllowNull()][object]$Object, [string]$Name)

    if ($null -eq $Object) { return }

    if ($Object -is [System.Collections.IDictionary]) {
        $Object.Remove($Name)
        return
    }

    if ($null -ne $Object.PSObject.Properties[$Name]) {
        $Object.PSObject.Properties.Remove($Name)
    }
}

function ConvertTo-JsonObject {
    param([System.Collections.IDictionary]$Dictionary)

    $result = [pscustomobject]@{}

    foreach ($key in $Dictionary.Keys) {
        Add-Member -InputObject $result `
            -MemberType NoteProperty `
            -Name ([string]$key) `
            -Value $Dictionary[$key]
    }

    return $result
}

# Asset helpers

function Get-AssetFileName {
    param([string]$Asset)

    return [System.IO.Path]::GetFileName($Asset.Replace("\", "/"))
}

function Test-SystemDll {
    param([string]$Asset)

    return ((Get-AssetFileName $Asset) -match '^System.*\.dll$')
}

function Test-SystemDllExcluded {
    param([string]$Asset)

    $filename = Get-AssetFileName $Asset
    return ($SystemDllExcludeList -contains $filename)
}

function Test-RuntimePack {
    param([object]$Libraries, [string]$LibraryName)

    return ((Get-JsonProperty (Get-JsonProperty $Libraries $LibraryName) "type") -eq "runtimepack")
}

function Test-EligibleAsset {
    param([string]$Section, [string]$Asset, [object]$Metadata)

    if ($Asset -notmatch '\.dll$') { return $false }

    # 排除指定的 System 程序集
    if (Test-SystemDllExcluded $Asset) { return $false }

    if ($Section -eq "runtimeTargets") {
        if ((Get-JsonProperty $Metadata "assetType") -ne "runtime") {
            return $false
        }
    }

    return $true
}

function Find-OutputFile {
    param([string]$Directory, [string]$FileName)

    if (-not (Test-Path -LiteralPath $Directory -PathType Container)) {
        return $null
    }

    $path = Join-Path $Directory $FileName

    if (Test-Path -LiteralPath $path -PathType Leaf) {
        return Get-Item -LiteralPath $path
    }

    $matches = @(
        Get-ChildItem -LiteralPath $Directory -File |
            Where-Object { $_.Name -ieq $FileName }
    )

    if ($matches.Count -gt 1) {
        throw "Multiple files match '$FileName' in '$Directory'."
    }

    if ($matches.Count -eq 1) {
        return $matches[0]
    }

    return $null
}

# Initialization

$DepsPath = [System.IO.Path]::GetFullPath($DepsPath)

if (-not (Test-Path -LiteralPath $DepsPath -PathType Leaf)) {
    throw "deps.json not found: $DepsPath"
}

$RootDirectory = Split-Path -Parent $DepsPath
$KernelDirectory = Join-Path $RootDirectory $KernelDirectoryName
$LibsDirectory = Join-Path $RootDirectory $LibsDirectoryName
$PdbDirectory = Join-Path $RootDirectory "pdb"

if ($KernelDirectoryName -eq $LibsDirectoryName) {
    throw "KernelDirectoryName and LibsDirectoryName cannot be identical."
}

$KeepSet = [System.Collections.Generic.HashSet[string]]::new(
    [System.StringComparer]::OrdinalIgnoreCase
)

foreach ($name in ($Keep -split ';')) {
    $name = $name.Trim()

    if ($name) {
        [void]$KeepSet.Add($name)
    }
}

$json = Get-Content -LiteralPath $DepsPath -Raw | ConvertFrom-Json

if ($null -eq $json.libraries -or $null -eq $json.targets) {
    throw "Invalid deps.json: missing libraries or targets."
}

# Phase 1: Identify Kernel assemblies

$KernelFiles = @()
$StripLibraries = @()

foreach ($libraryName in (Get-JsonPropertyNames $json.libraries)) {
    $assemblyName = ($libraryName -split '/')[0]

    if ($assemblyName -like 'NacreCraft*' -and
        -not $KeepSet.Contains($assemblyName)) {
        $StripLibraries += $libraryName
    }
}

foreach ($file in Get-ChildItem -LiteralPath $RootDirectory -File -Filter "NacreCraft*.dll") {
    if (-not $KeepSet.Contains([System.IO.Path]::GetFileNameWithoutExtension($file.Name))) {
        $KernelFiles += $file
    }
}

# Phase 2: Remove Kernel entries and dependencies

foreach ($libraryName in $StripLibraries) {
    Remove-JsonProperty $json.libraries $libraryName
}

foreach ($targetName in (Get-JsonPropertyNames $json.targets)) {
    $target = Get-JsonProperty $json.targets $targetName

    foreach ($libraryName in $StripLibraries) {
        Remove-JsonProperty $target $libraryName
    }

    foreach ($entryName in (Get-JsonPropertyNames $target)) {
        $dependencies = Get-JsonProperty (
            Get-JsonProperty $target $entryName
        ) "dependencies"

        foreach ($dependencyName in (Get-JsonPropertyNames $dependencies)) {
            if ($dependencyName -like 'NacreCraft*' -and
                -not $KeepSet.Contains($dependencyName)) {
                Remove-JsonProperty $dependencies $dependencyName
            }
        }
    }
}

# Phase 3: Collect managed dependency names

$AssetNames = [System.Collections.Generic.HashSet[string]]::new(
    [System.StringComparer]::OrdinalIgnoreCase
)

foreach ($targetName in (Get-JsonPropertyNames $json.targets)) {
    $target = Get-JsonProperty $json.targets $targetName

    foreach ($libraryName in (Get-JsonPropertyNames $target)) {
        $isRuntimePack = Test-RuntimePack $json.libraries $libraryName
        $package = Get-JsonProperty $target $libraryName

        foreach ($section in @("runtime", "resources", "runtimeTargets")) {
            $collection = Get-JsonProperty $package $section

            foreach ($assetName in (Get-JsonPropertyNames $collection)) {
                $metadata = Get-JsonProperty $collection $assetName

                if (-not (Test-EligibleAsset $section $assetName $metadata)) {
                    continue
                }

                # RuntimePack 只允许 System 程序集参与移动
                if ($isRuntimePack -and -not (Test-SystemDll $assetName)) {
                    continue
                }

                [void]$AssetNames.Add((Get-AssetFileName $assetName))
            }
        }
    }
}

$appName = [System.IO.Path]::GetFileNameWithoutExtension(
    [System.IO.Path]::GetFileNameWithoutExtension($DepsPath)
)

[void]$AssetNames.Remove("$appName.dll")

# Phase 4: Build libs move plan

$MovePlan = @{}

foreach ($filename in $AssetNames) {
    $sourceFile = Find-OutputFile $RootDirectory $filename

    if ($null -eq $sourceFile) {
        $sourceFile = Find-OutputFile $LibsDirectory $filename
    }

    if ($null -eq $sourceFile) {
        continue
    }

    $MovePlan[$filename] = [pscustomobject]@{
        Source      = $sourceFile.FullName
        Destination = Join-Path $LibsDirectory $filename
    }
}

# Phase 5: Rewrite deps.json

foreach ($targetName in (Get-JsonPropertyNames $json.targets)) {
    $target = Get-JsonProperty $json.targets $targetName

    foreach ($libraryName in (Get-JsonPropertyNames $target)) {
        $isRuntimePack = Test-RuntimePack $json.libraries $libraryName
        $package = Get-JsonProperty $target $libraryName

        foreach ($section in @("runtime", "resources", "runtimeTargets")) {
            $collection = Get-JsonProperty $package $section

            if ($null -eq $collection) {
                continue
            }

            $updated = [ordered]@{}

            foreach ($asset in (Get-JsonPropertyNames $collection)) {
                $metadata = Get-JsonProperty $collection $asset
                $newAsset = $asset

                if (Test-EligibleAsset $section $asset $metadata) {
                    # RuntimePack 中只允许 System 程序集重写
                    if (-not $isRuntimePack -or (Test-SystemDll $asset)) {
                        $filename = Get-AssetFileName $asset

                        if ($MovePlan.ContainsKey($filename)) {
                            $newAsset = "$LibsDirectoryName/$filename"

                            if ($null -eq $metadata -or
                                $metadata -isnot [pscustomobject]) {
                                $metadata = [pscustomobject]@{}
                            }

                            Set-JsonProperty $metadata "localPath" $newAsset
                        }
                    }
                }

                if ($updated.Contains($newAsset)) {
                    throw "Asset path collision in '$libraryName': $newAsset"
                }

                $updated.Add($newAsset, $metadata)
            }

            Set-JsonProperty $package $section (ConvertTo-JsonObject $updated)
        }
    }
}

# Phase 6: Move Kernel and managed assemblies

if ($KernelFiles.Count -gt 0) {
    New-Item -ItemType Directory -Path $KernelDirectory -Force | Out-Null

    foreach ($file in $KernelFiles) {
        Move-Item -LiteralPath $file.FullName `
            -Destination (Join-Path $KernelDirectory $file.Name) `
            -Force
    }
}

if ($MovePlan.Count -gt 0) {
    New-Item -ItemType Directory -Path $LibsDirectory -Force | Out-Null

    foreach ($entry in $MovePlan.Values) {
        if ([System.IO.Path]::GetFullPath($entry.Source) -eq
            [System.IO.Path]::GetFullPath($entry.Destination)) {
            continue
        }

        Move-Item -LiteralPath $entry.Source `
            -Destination $entry.Destination `
            -Force
    }
}

# Phase 7: Move PDB files

$pdbFiles = @(
    Get-ChildItem -LiteralPath $RootDirectory -File -Filter "*.pdb"
)

if ($pdbFiles.Count -gt 0) {
    New-Item -ItemType Directory -Path $PdbDirectory -Force | Out-Null

    foreach ($file in $pdbFiles) {
        Move-Item -LiteralPath $file.FullName `
            -Destination (Join-Path $PdbDirectory $file.Name) `
            -Force
    }
}

# Phase 8: Write deps.json atomically

$tempPath = "$DepsPath.tmp"

try {
    [System.IO.File]::WriteAllText(
        $tempPath,
        (ConvertTo-Json -InputObject $json -Depth 100),
        [System.Text.UTF8Encoding]::new($false)
    )

    Move-Item -LiteralPath $tempPath -Destination $DepsPath -Force
}
finally {
    if (Test-Path -LiteralPath $tempPath) {
        Remove-Item -LiteralPath $tempPath -Force
    }
}
