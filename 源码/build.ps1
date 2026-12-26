$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) {$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
    $exporter = Join-Path ([System.IO.Path]::GetTempPath()) ("HongYing-"+[Guid]::NewGuid().ToString("N")+".exe")
    try {
        & $compiler /nologo /optimize+ /unsafe /target:exe /out:$exporter /resource:原画\盘龙红缨枪.png,HongYing.Dragon.png /resource:原画\狮首圆盾.png,HongYing.Shield.png /resource:原画\合扇.png,HongYing.Fan.png /resource:原画\青铜指虎.png,HongYing.Bronze.png 源码\FanMotion.cs 源码\Companion.cs 源码\Native.cs 源码\Spear.cs 源码\Silk.cs 源码\Tassel.cs 源码\Export.cs
        if($LASTEXITCODE){throw '指针导出工具编译失败'}
        & $exporter
        if($LASTEXITCODE){throw '指针导出失败'}
    } finally {
        if(Test-Path -LiteralPath $exporter){Remove-Item -LiteralPath $exporter}
    }
    & $compiler /nologo /optimize+ /unsafe /target:winexe /platform:anycpu /win32icon:源码\HongYing.ico /out:红缨枪.exe /resource:原画\盘龙红缨枪.png,HongYing.Dragon.png /resource:原画\狮首圆盾.png,HongYing.Shield.png /resource:原画\合扇.png,HongYing.Fan.png /resource:原画\青铜指虎.png,HongYing.Bronze.png 源码\FanMotion.cs 源码\Companion.cs 源码\Native.cs 源码\Spear.cs 源码\Silk.cs 源码\Tassel.cs 源码\Strike.cs 源码\SpearAction.cs 源码\Overlay.cs 源码\App.cs
    if($LASTEXITCODE){throw '请先退出正在运行的红缨枪，然后重新编译。'}
    & $compiler /nologo /optimize+ /target:winexe /out:退出并还原.exe 源码\Stop.cs
    if($LASTEXITCODE){throw '退出工具编译失败'}
} finally {
    Pop-Location
}
