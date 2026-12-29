# Builds "Party Lyc.exe" with the compiler that comes with Windows. Nothing to download.
# Add -Install to also copy it to your programs and make Desktop and Start menu shortcuts.
param([switch]$Install)
$ErrorActionPreference = 'Stop'
$net = "$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$meta = "$env:windir\System32\WinMetadata"
$exe = "$PSScriptRoot\Party Lyc.exe"
$options = @('/nologo', '/target:winexe', '/optimize+', '/platform:x64', "/out:$exe", "/win32icon:$PSScriptRoot\icon.ico",
    "/r:$net\System.Runtime.dll", "/r:$net\System.Runtime.InteropServices.WindowsRuntime.dll",
    "/r:$meta\Windows.Foundation.winmd", "/r:$meta\Windows.Media.winmd", "/r:$meta\Windows.Storage.winmd",
    "/resource:$PSScriptRoot\index.html,index.html", "/resource:$PSScriptRoot\icon.png,icon.png")
$options += Get-ChildItem "$PSScriptRoot\store\*.jpg" | ForEach-Object { "/resource:$($_.FullName),$($_.Name)" }
& "$net\csc.exe" $options "$PSScriptRoot\PartyLyc.cs"
if ($LASTEXITCODE) { throw 'The build failed' }
"Built $exe"

if ($Install) {
    $home_ = "$env:LOCALAPPDATA\Programs\Party Lyc"
    New-Item -ItemType Directory -Force $home_ | Out-Null
    Copy-Item $exe $home_ -Force
    $shell = New-Object -ComObject WScript.Shell
    foreach ($place in 'Desktop', 'Programs') {
        $link = $shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath($place)) 'Party Lyc.lnk'))
        $link.TargetPath = "$home_\Party Lyc.exe"; $link.WorkingDirectory = $home_; $link.Description = 'Animated lyrics for Spotube'; $link.Save()
    }
    "Installed in $home_"
}
