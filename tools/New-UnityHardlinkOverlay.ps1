[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $SourcePlayerPath,

    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory,

    [Parameter(Mandatory = $true)]
    [hashtable] $ReplacementFiles
)

$ErrorActionPreference = 'Stop'
$currentProcess = Get-Process -Id $PID
$currentProcess.ProcessorAffinity = [IntPtr]1
if ($currentProcess.ProcessorAffinity.ToInt64() -ne 1) {
    throw 'The overlay generator could not confirm the required single-core affinity mask 0x1.'
}

if (-not ('Round55BuildTools.HardLink' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Round55BuildTools
{
    public static class HardLink
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateHardLinkW")]
        private static extern bool CreateHardLinkNative(string newPath, string existingPath, IntPtr securityAttributes);

        public static void Create(string newPath, string existingPath)
        {
            if (!CreateHardLinkNative(newPath, existingPath, IntPtr.Zero))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Hard link creation failed: " + newPath);
        }
    }
}
'@
}

$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$buildRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot 'build')).TrimEnd('\') + '\'
$outputRoot = [IO.Path]::GetFullPath($OutputDirectory)
if (-not $outputRoot.StartsWith($buildRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw "OutputDirectory must be a new directory inside the repository build folder: $buildRoot"
}
if (Test-Path -LiteralPath $outputRoot) {
    throw "Refusing to reuse an existing output directory: $outputRoot"
}

$sourceExecutable = (Resolve-Path -LiteralPath $SourcePlayerPath -ErrorAction Stop).Path
if ([IO.Path]::GetExtension($sourceExecutable) -ine '.exe') {
    throw "SourcePlayerPath must be a Unity Player executable: $sourceExecutable"
}
$sourceRoot = [IO.Path]::GetDirectoryName($sourceExecutable)
$sourceDataLeaf = [IO.Path]::GetFileNameWithoutExtension($sourceExecutable) + '_Data'
$sourceDataRoot = Join-Path $sourceRoot $sourceDataLeaf
if (-not (Test-Path -LiteralPath $sourceDataRoot -PathType Container)) {
    throw "Unity Player data directory is missing: $sourceDataRoot"
}
$outputDataRoot = Join-Path $outputRoot $sourceDataLeaf

$replacementMap = @{}
foreach ($entry in $ReplacementFiles.GetEnumerator()) {
    $relativePath = [string]$entry.Key
    $relativeSegments = $relativePath.Replace('/', '\').Split([char[]]@(92))
    if ([IO.Path]::IsPathRooted($relativePath) -or $relativeSegments -contains '..') {
        throw "Replacement key must be a relative path inside Player_Data: $relativePath"
    }
    $resolvedSource = (Resolve-Path -LiteralPath ([string]$entry.Value) -ErrorAction Stop).Path
    if (-not (Test-Path -LiteralPath $resolvedSource -PathType Leaf)) {
        throw "Replacement source is not a file: $resolvedSource"
    }
    $normalizedRelativePath = $relativePath.Replace('/', '\')
    if ($normalizedRelativePath.StartsWith($sourceDataLeaf + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw "Replacement key repeats the Player_Data directory; keys are relative to Player_Data and must begin with a file subpath such as Managed\Assembly-CSharp.dll: $relativePath"
    }
    $sourceDataTarget = [IO.Path]::GetFullPath((Join-Path $sourceDataRoot $normalizedRelativePath))
    $sourceDataPrefix = $sourceDataRoot.TrimEnd('\') + '\'
    if (-not $sourceDataTarget.StartsWith($sourceDataPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Replacement key escaped the source Player_Data directory: $relativePath"
    }
    if (-not (Test-Path -LiteralPath $sourceDataTarget -PathType Leaf)) {
        throw "Replacement key must match an existing file relative to Player_Data (for example, Managed\Assembly-CSharp.dll): $relativePath"
    }
    $replacementMap[$normalizedRelativePath] = $resolvedSource
}

[IO.Directory]::CreateDirectory($outputRoot) | Out-Null
[IO.Directory]::CreateDirectory($outputDataRoot) | Out-Null
foreach ($sourceDirectory in [IO.Directory]::EnumerateDirectories($sourceDataRoot, '*', [IO.SearchOption]::AllDirectories)) {
    $relativeDirectory = $sourceDirectory.Substring($sourceDataRoot.Length).TrimStart('\')
    [IO.Directory]::CreateDirectory((Join-Path $outputDataRoot $relativeDirectory)) | Out-Null
}

$hardlinkedFileCount = 0
foreach ($sourceFile in [IO.Directory]::EnumerateFiles($sourceRoot, '*', [IO.SearchOption]::TopDirectoryOnly)) {
    $outputFile = Join-Path $outputRoot ([IO.Path]::GetFileName($sourceFile))
    [Round55BuildTools.HardLink]::Create($outputFile, $sourceFile)
    $hardlinkedFileCount++
}

foreach ($runtimeDirectoryName in @('MonoBleedingEdge', 'D3D12')) {
    $sourceRuntimeRoot = Join-Path $sourceRoot $runtimeDirectoryName
    if (-not (Test-Path -LiteralPath $sourceRuntimeRoot -PathType Container)) {
        continue
    }

    $outputRuntimeRoot = Join-Path $outputRoot $runtimeDirectoryName
    [IO.Directory]::CreateDirectory($outputRuntimeRoot) | Out-Null
    foreach ($sourceDirectory in [IO.Directory]::EnumerateDirectories($sourceRuntimeRoot, '*', [IO.SearchOption]::AllDirectories)) {
        $relativeDirectory = $sourceDirectory.Substring($sourceRuntimeRoot.Length).TrimStart('\')
        [IO.Directory]::CreateDirectory((Join-Path $outputRuntimeRoot $relativeDirectory)) | Out-Null
    }
    foreach ($sourceFile in [IO.Directory]::EnumerateFiles($sourceRuntimeRoot, '*', [IO.SearchOption]::AllDirectories)) {
        $relativeFile = $sourceFile.Substring($sourceRuntimeRoot.Length).TrimStart('\')
        [Round55BuildTools.HardLink]::Create((Join-Path $outputRuntimeRoot $relativeFile), $sourceFile)
        $hardlinkedFileCount++
    }
}

foreach ($sourceFile in [IO.Directory]::EnumerateFiles($sourceDataRoot, '*', [IO.SearchOption]::AllDirectories)) {
    $relativeFile = $sourceFile.Substring($sourceDataRoot.Length).TrimStart('\')
    if ($replacementMap.ContainsKey($relativeFile)) {
        continue
    }

    $outputFile = Join-Path $outputDataRoot $relativeFile
    [Round55BuildTools.HardLink]::Create($outputFile, $sourceFile)
    $hardlinkedFileCount++
}

foreach ($replacementKey in $replacementMap.Keys) {
    $outputFile = Join-Path $outputDataRoot $replacementKey
    if (-not $outputFile.StartsWith($outputDataRoot.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw "Replacement escaped the Player_Data directory: $outputFile"
    }
    $parentDirectory = [IO.Path]::GetDirectoryName($outputFile)
    [IO.Directory]::CreateDirectory($parentDirectory) | Out-Null
    Copy-Item -LiteralPath $replacementMap[$replacementKey] -Destination $outputFile
    $sourceHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $replacementMap[$replacementKey]).Hash
    $outputHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $outputFile).Hash
    if ($sourceHash -ne $outputHash) {
        throw "Replacement hash verification failed: $outputFile"
    }
}

$outputExecutable = Join-Path $outputRoot ([IO.Path]::GetFileName($sourceExecutable))
if (-not (Test-Path -LiteralPath $outputExecutable -PathType Leaf) -or -not (Test-Path -LiteralPath $outputDataRoot -PathType Container)) {
    throw 'The hard-link overlay is incomplete: expected Player executable and matching data directory.'
}

[pscustomobject]@{
    PlayerPath = $outputExecutable
    DataDirectory = $outputDataRoot
    HardlinkedFileCount = $hardlinkedFileCount
    ReplacementCount = $replacementMap.Count
}
