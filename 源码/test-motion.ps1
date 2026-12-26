$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $cc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if(!(Test-Path -LiteralPath $cc)){$cc=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'}
    $test=Join-Path ([IO.Path]::GetTempPath()) ('HongYing-Motion-'+[Guid]::NewGuid().ToString('N')+'.exe')
    try {
        & $cc /nologo /optimize+ /unsafe /codepage:65001 /main:Checks "/out:$test" /resource:原画\盘龙红缨枪.png,HongYing.Dragon.png /resource:原画\狮首圆盾.png,HongYing.Shield.png /resource:原画\合扇.png,HongYing.Fan.png /resource:原画\青铜指虎.png,HongYing.Bronze.png 源码\FanMotion.cs 源码\Companion.cs 源码\Native.cs 源码\Spear.cs 源码\Silk.cs 源码\Tassel.cs 源码\Strike.cs 源码\SpearAction.cs 源码\Overlay.cs 源码\App.cs 源码\Tests.cs 源码\BronzeTests.cs
        if($LASTEXITCODE){throw '动画测试编译失败'}
        & $test math
        if($LASTEXITCODE){throw '动画测试失败'}
    } finally {
        if(Test-Path -LiteralPath $test){Remove-Item -LiteralPath $test}
    }
} finally {Pop-Location}
