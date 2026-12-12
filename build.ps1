param([string]$PlayniteSdkPath)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    dotnet build PlayniteScreenshots.csproj -c Release "-p:PathMap=$PSScriptRoot=/_" -p:NuGetAudit=false "-p:PlayniteSdkPath=$PlayniteSdkPath"
    if ($LASTEXITCODE) { throw 'Build failed' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $manifest = Get-Content -LiteralPath 'bin/Release/net48/extension.yaml' -Raw
    if ($manifest -notmatch '(?m)^Type: GenericPlugin\s*$') { throw 'Expected Type: GenericPlugin' }
    if ($manifest -notmatch '(?m)^Version: (\d+\.\d+\.\d+)\s*$') { throw 'Invalid version' }
    $package = Join-Path $PSScriptRoot ('PlayniteScreenshots_' + $Matches[1].Replace('.', '_') + '.pext')
    $zip = [IO.Compression.ZipFile]::Open("$package.tmp", 'Create')
    try {
        foreach ($file in 'extension.yaml','PlayniteScreenshots.dll') {
            $source = Join-Path $PSScriptRoot "bin/Release/net48/$file"
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$source,$file)
        }
    } finally { $zip.Dispose() }
    Move-Item -LiteralPath "$package.tmp" -Destination $package -Force
    Write-Output $package
} finally { Pop-Location }
