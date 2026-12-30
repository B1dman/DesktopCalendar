param([switch]$DesktopTest, [string]$Net35)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path $compiler)) { throw '需要 64 位 Windows 和 .NET Framework 4.x 编译器。' }
$build = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Path $build -Force | Out-Null
$oldTemp, $oldTmp = $env:TEMP, $env:TMP
Push-Location $build
try {
    $env:TEMP = $env:TMP = $build
    $flags = @('/nologo', '/codepage:65001', '..\src\Desk.cs', '..\src\Editor.cs', '..\src\Weekly.cs')
    & $compiler /target:exe /define:TESTS /out:check.exe ..\tests\CalendarTests.cs @flags
    if ($LASTEXITCODE) { throw '测试程序编译失败' }
    .\check.exe --test
    if ($LASTEXITCODE -or (Get-Content -Raw test.log) -ne 'OK') { throw '功能测试失败' }
    if ($DesktopTest) {
        .\check.exe --dock
        if ($LASTEXITCODE -or (Get-Content dock.log -Tail 1) -ne 'OK') { throw '桌面交互测试失败' }
    }
    & $compiler /target:winexe /optimize+ /win32icon:..\src\app.ico /out:DesktopCalendar.exe @flags
    if ($LASTEXITCODE) { throw '发布程序编译失败' }
    if ($Net35) {
        $refs = foreach ($lib in 'mscorlib','System','System.Core','System.Xml','System.Xml.Linq','System.Drawing','System.Windows.Forms') {
            '/r:' + (Resolve-Path (Join-Path $Net35 "$lib.dll")).Path
        }
        & $compiler /noconfig /nostdlib+ /platform:anycpu /target:winexe /optimize+ /win32icon:..\src\app.ico /out:DesktopCalendar-Win7.exe @refs @flags
        if ($LASTEXITCODE) { throw 'Win7 compile failed' }
        Copy-Item ..\src\Win7.config DesktopCalendar-Win7.exe.config -Force
        & $compiler /noconfig /nostdlib+ /platform:anycpu /target:exe /define:TESTS /out:check35.exe ..\tests\CalendarTests.cs @refs @flags
        if ($LASTEXITCODE) { throw 'Win7 test compile failed' }
        Copy-Item ..\src\Win7.config check35.exe.config -Force
        .\check35.exe --test
        if ($LASTEXITCODE -or (Get-Content -Raw test.log) -ne 'OK') { throw 'Win7 test failed' }
    }
    Write-Host "测试通过，输出文件为 $build\DesktopCalendar.exe"
} finally {
    Pop-Location
    $env:TEMP, $env:TMP = $oldTemp, $oldTmp
}
