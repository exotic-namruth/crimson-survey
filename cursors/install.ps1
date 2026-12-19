# Applies the Crimson Survey cursor scheme for the current user.
# A backup of your current cursors is written to cursors-backup.reg first;
# double-click that file to restore them.
$ErrorActionPreference = 'Stop'
$dir = $PSScriptRoot
$key = 'HKCU:\Control Panel\Cursors'
reg export 'HKCU\Control Panel\Cursors' (Join-Path $dir 'cursors-backup.reg') /y | Out-Null

$map = [ordered]@{
    Arrow = 'arrow'; AppStarting = 'working'; Wait = 'busy'; Crosshair = 'cross'
    IBeam = 'text';  No = 'no'; SizeNS = 'ns'; SizeWE = 'we'
    SizeNWSE = 'nwse'; SizeNESW = 'nesw'; SizeAll = 'move'; Hand = 'link'
}
foreach ($name in $map.Keys) { Set-ItemProperty $key -Name $name -Value (Join-Path $dir "$($map[$name]).cur") }
Set-ItemProperty $key -Name '(default)' -Value 'Crimson Survey'

# SPI_SETCURSORS: reload cursors without signing out
Add-Type -Namespace CS -Name U -MemberDefinition '[DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a, uint b, System.IntPtr c, uint d);'
[CS.U]::SystemParametersInfo(0x57, 0, [IntPtr]::Zero, 3) | Out-Null
Write-Host 'Crimson Survey cursors applied. Keep this folder in place: Windows loads the .cur files from here.'
