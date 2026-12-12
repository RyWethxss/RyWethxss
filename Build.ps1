param([switch]$Check)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    . .\env.ps1
    . .\Icon.ps1
    $target=if($Check){'exe'}else{'winexe'}
    $file=if($Check){'Verify.exe'}else{'Suzul.exe'}
    & "$fx\csc.exe" /nologo /optimize+ /platform:x64 /target:$target /win32icon:Suzul.ico @refs /out:$file /resource:Panel.xaml,Panel.xaml App.cs Lyrics.cs Stage.cs Controller.cs Panel.cs Prefs.cs Meter.cs Sync.cs Mood.cs Engine.cs TypeStyles.cs Workshop.cs
    if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
} finally { Pop-Location }
