<#
.SYNOPSIS
  KSD Foundation Designer - Phase 0, Session P0-01: Windows toolchain and ETABS inventory.

.DESCRIPTION
  READ-ONLY. Records the toolchain, ETABS installations, CSI API assemblies (versions, bitness,
  SHA-256), the .NET Framework release, running ETABS processes and the SHA-256 of the declared
  disposable fixture. It never starts, stops, registers or modifies ETABS, never opens a model and
  never writes outside -OutDir.

  Installation locations are CANDIDATES only (MDP §10): the script searches, it does not assume.

.PARAMETER FixturePath
  Full path of the DISPOSABLE, already-analysed ETABS fixture (.EDB). Never a real project.

.PARAMETER OutDir
  Evidence directory. A timestamped JSON file and a transcript are written here.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\P0-01-Inventory.ps1 `
      -FixturePath D:\KSD-P0\fixture\P0-01-fixture.EDB -OutDir D:\KSD-P0\evidence
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [string] $FixturePath,
    [Parameter(Mandatory = $true)] [string] $OutDir
)

$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$stamp = (Get-Date).ToUniversalTime().ToString('yyyyMMddTHHmmssZ')
$transcript = Join-Path $OutDir "P0-01-inventory-$stamp.transcript.txt"
Start-Transcript -Path $transcript | Out-Null

function Try-Cmd([string] $exe, [string[]] $argList) {
    $cmd = Get-Command $exe -ErrorAction SilentlyContinue
    if (-not $cmd) { return [ordered]@{ command = "$exe $($argList -join ' ')"; found = $false; exitCode = $null; output = $null } }
    $out = & $exe @argList 2>&1 | Out-String
    return [ordered]@{ command = "$exe $($argList -join ' ')"; found = $true; exitCode = $LASTEXITCODE; output = $out.Trim() }
}

function Get-PeMachine([string] $path) {
    # Reads the PE header machine field: 0x8664 = x64, 0x14c = x86. Read-only.
    try {
        $fs = [System.IO.File]::Open($path, 'Open', 'Read', 'ReadWrite')
        try {
            $br = New-Object System.IO.BinaryReader($fs)
            $fs.Seek(0x3C, 'Begin') | Out-Null; $pe = $br.ReadInt32()
            $fs.Seek($pe + 4, 'Begin') | Out-Null; $m = $br.ReadUInt16()
            switch ($m) { 0x8664 { 'x64' } 0x14c { 'x86 or AnyCPU' } default { ('0x{0:X}' -f $m) } }
        } finally { $fs.Dispose() }
    } catch { "unreadable: $($_.Exception.Message)" }
}

function Safe-Hash([string] $path) {
    # A file held open exclusively (e.g. by ETABS) must not abort the inventory; record the error instead.
    try { return (Get-FileHash -Algorithm SHA256 -LiteralPath $path -ErrorAction Stop).Hash }
    catch { return "ERROR: $($_.Exception.Message)" }
}

function Describe-File([string] $path) {
    $fi = Get-Item -LiteralPath $path -ErrorAction SilentlyContinue
    if (-not $fi) { return $null }
    $ver = $fi.VersionInfo
    $asmName = $null
    try { $asmName = [System.Reflection.AssemblyName]::GetAssemblyName($fi.FullName).FullName } catch { $asmName = "not a .NET assembly or unreadable: $($_.Exception.Message)" }
    return [ordered]@{
        path           = $fi.FullName
        length         = $fi.Length
        lastWriteUtc   = $fi.LastWriteTimeUtc.ToString('o')
        sha256         = (Safe-Hash $fi.FullName)
        fileVersion    = $ver.FileVersion
        productVersion = $ver.ProductVersion
        assemblyName   = $asmName
        peMachine      = Get-PeMachine $fi.FullName
    }
}

$result = [ordered]@{
    session      = 'P0-01'
    utcStart     = (Get-Date).ToUniversalTime().ToString('o')
    machine      = $env:COMPUTERNAME
    user         = $env:USERNAME
    os           = (Get-CimInstance Win32_OperatingSystem | Select-Object Caption, Version, BuildNumber, OSArchitecture)
    powershell   = $PSVersionTable.PSVersion.ToString()
    tools        = [ordered]@{
        dotnetInfo     = Try-Cmd 'dotnet' @('--info')
        dotnetSdks     = Try-Cmd 'dotnet' @('--list-sdks')
        dotnetRuntimes = Try-Cmd 'dotnet' @('--list-runtimes')
        git            = Try-Cmd 'git' @('--version')
    }
    netFramework = $null
    etabs        = @()
    apiAssemblies = @()
    processes    = @()
    fixture      = $null
    verdicts     = [ordered]@{}
}

# .NET Framework 4.x release key (528040+ = 4.8). Read-only registry query.
try {
    $rel = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction Stop).Release
    $result.netFramework = [ordered]@{ releaseKey = $rel; atLeast48 = ($rel -ge 528040) }
} catch { $result.netFramework = [ordered]@{ releaseKey = $null; error = $_.Exception.Message } }

# Candidate ETABS installation roots (discovered, not assumed).
$roots = @("$env:ProgramFiles\Computers and Structures", "${env:ProgramFiles(x86)}\Computers and Structures") |
         Where-Object { $_ -and (Test-Path $_) }
foreach ($root in $roots) {
    Get-ChildItem -Path $root -Directory -Filter 'ETABS*' -ErrorAction SilentlyContinue | ForEach-Object {
        $exe = Join-Path $_.FullName 'ETABS.exe'
        $result.etabs += [ordered]@{ folder = $_.FullName; etabsExe = (Describe-File $exe) }
        Get-ChildItem -Path $_.FullName -Recurse -Depth 2 -Include 'ETABSv1.dll','CSiAPIv1.dll','ETABSv1.tlb','RegisterETABS.exe' -ErrorAction SilentlyContinue |
            ForEach-Object { $result.apiAssemblies += (Describe-File $_.FullName) }
    }
}

# Running ETABS processes (process ownership evidence). Observed only.
Get-Process -Name 'ETABS' -ErrorAction SilentlyContinue | ForEach-Object {
    $p = $_
    $path = $null; $start = $null
    try { $path = $p.Path } catch { }
    try { $start = $p.StartTime.ToUniversalTime().ToString('o') } catch { }
    $result.processes += [ordered]@{ id = $p.Id; path = $path; startUtc = $start; mainWindowTitle = $p.MainWindowTitle }
}

# Fixture fingerprint.
if (Test-Path -LiteralPath $FixturePath) {
    $result.fixture = Describe-File $FixturePath
    $dir = Split-Path -Parent $FixturePath
    $base = [System.IO.Path]::GetFileNameWithoutExtension($FixturePath)
    $result.fixture.siblings = @(Get-ChildItem -LiteralPath $dir -File -ErrorAction SilentlyContinue |
        Where-Object { $_.BaseName -eq $base } |
        ForEach-Object { [ordered]@{ name = $_.Name; length = $_.Length; sha256 = (Safe-Hash $_.FullName) } })
} else {
    $result.fixture = [ordered]@{ path = $FixturePath; error = 'not found' }
}

# Verdicts for the inventory items (MDP §11 vocabulary).
$result.verdicts.dotnetSdk      = if ($result.tools.dotnetSdks.found -and $result.tools.dotnetSdks.output) { 'PASS' } else { 'BLOCKED' }
$result.verdicts.netFramework48 = if ($result.netFramework.atLeast48) { 'PASS' } else { 'BLOCKED' }
$result.verdicts.etabsInstalled = if ($result.etabs.Count -gt 0) { 'PASS' } else { 'BLOCKED' }
$result.verdicts.apiAssembly    = if (@($result.apiAssemblies | Where-Object { $_.path -like '*ETABSv1.dll' }).Count -gt 0) { 'PASS' } else { 'BLOCKED' }
$result.verdicts.fixturePresent = if ($result.fixture.sha256 -and -not ("$($result.fixture.sha256)".StartsWith('ERROR'))) { 'PASS' } else { 'BLOCKED' }
$result.verdicts.singleEtabsInstance = if (@($result.processes).Count -eq 1) { 'PASS' } elseif (@($result.processes).Count -eq 0) { 'NOT RUN (ETABS not running)' } else { 'BLOCKED (multiple instances)' }
$result.utcEnd = (Get-Date).ToUniversalTime().ToString('o')

$json = Join-Path $OutDir "P0-01-inventory-$stamp.json"
$result | ConvertTo-Json -Depth 8 | Set-Content -Path $json -Encoding UTF8
Write-Host "Inventory written: $json"
$result.verdicts.GetEnumerator() | ForEach-Object { Write-Host ("  {0,-16} {1}" -f $_.Key, $_.Value) }
Stop-Transcript | Out-Null
