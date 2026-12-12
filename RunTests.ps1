$ErrorActionPreference="Stop"
Push-Location $PSScriptRoot
try{
    . .\env.ps1
    & "$fx\csc.exe" /nologo @refs /resource:Panel.xaml,Panel.xaml /main:Suzul.Tests /out:Tests.exe Tests.cs App.cs Lyrics.cs Stage.cs Controller.cs Panel.cs Prefs.cs Meter.cs Sync.cs Mood.cs Engine.cs TypeStyles.cs Workshop.cs
    if($LASTEXITCODE -ne 0){throw "Compilation failed"}
    .\Tests.exe
    if($LASTEXITCODE -ne 0){throw "Test failed"}
}finally{Pop-Location}
