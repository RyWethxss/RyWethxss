$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$wm="$env:windir\System32\WinMetadata"
$refs=@("/r:$fx\System.Runtime.WindowsRuntime.dll","/r:$wm\Windows.Media.winmd","/r:$wm\Windows.Foundation.winmd","/r:$wm\Windows.Storage.winmd","/r:$wm\Windows.ApplicationModel.winmd")
$refs+=@("/r:$fx\System.Runtime.dll","/r:$fx\System.Runtime.InteropServices.WindowsRuntime.dll")
$refs+=@("/r:System.Net.Http.dll","/r:System.Web.Extensions.dll","/r:System.Drawing.dll","/r:System.Windows.Forms.dll","/r:System.Xaml.dll","/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll")
