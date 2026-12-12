param([Parameter(Mandatory)][string]$dir)
# Run with 32-bit Windows PowerShell and pass the Playnite installation directory.
$ErrorActionPreference='Stop'
$a=[Reflection.Assembly]::LoadFrom("$dir/Playnite.dll")
$yaml=[Reflection.Assembly]::LoadFrom("$dir/YamlDotNet.dll")
$ErrorActionPreference='Stop'
$sdk=[Reflection.Assembly]::LoadFrom("$dir/Playnite.SDK.dll")
# Match Playnite's SDK binding when testing an in-memory assembly outside Playnite.
[AppDomain]::CurrentDomain.add_AssemblyResolve({
    param($sender, $eventArgs)
    if ($eventArgs.Name.StartsWith('Playnite.SDK,')) { return $sdk }
})
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z=[IO.Compression.ZipFile]::OpenRead((Get-ChildItem $PSScriptRoot -Filter 'PlayniteScreenshots_*.pext' | Sort-Object LastWriteTime -Descending | Select-Object -First 1).FullName)
$r=[IO.StreamReader]::new($z.GetEntry('extension.yaml').Open())
$m=(New-Object YamlDotNet.Serialization.DeserializerBuilder).Build().Deserialize($r.ReadToEnd(),[Playnite.ExtensionManifest])
$m.Version.ToString()
$ms=New-Object IO.MemoryStream
$z.GetEntry($m.Module).Open().CopyTo($ms)
$p=[Reflection.Assembly]::Load($ms.ToArray())
$z.Dispose()
$p.GetType('PlayniteScreenshots.PluginEntry').BaseType.FullName
$resolve=$p.GetType('PlayniteScreenshots.ScreenshotPath').GetMethod('Resolve')
$g=New-Object Playnite.SDK.Models.Game
$g.Name='Test:Game'
$g.GameId='123'
$t=[datetime]'2026-12-12 12:34:56'
function Get-TestPath([string]$template) { $resolve.Invoke($null,@($template,$g.PSObject.BaseObject,$dir,$t)) }
foreach($case in @(
@('D:\Games\{GameName}', 'D:\Games\Test_Game'),
@('{PlayniteDir}\{DatabaseId}\{GameId}\{GameName}',(Join-Path $dir ($g.Id.ToString()+'\123\Test_Game'))),
@('D:\Fixed','D:\Fixed'))){
$actual=Get-TestPath $case[0]
if ($actual -ne ($case[1]+'\2026-12-12_12-34-56_000.png')) { throw $actual }
Write-Output "PASS $($case[0])"
}
foreach($bad in '%USERPROFILE%\Games','{USERPROFILE}\Games','{Pictures}\Games','D:\{Year}','D:\{Platform}','D:\{Name}','relative\{GameName}','D:\{MissingToken}','D:\{GameName','D:\CON','D:\{Version}','D:\..\foo'){
try { Get-TestPath $bad } catch { Write-Output "Rejected $bad"; continue }
throw "Accepted $bad"
}
