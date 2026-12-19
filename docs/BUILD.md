# 从源码构建随身工坊

[返回项目首页](../README.md) · [下载已编译的插件](https://github.com/xmwy0712/Terraria-Pocket-Workshop/releases/latest)

本项目面向 **Windows、Steam 原版 Terraria 1.4.6.2、XNA 4.0**。构建需要已安装的游戏、.NET Framework 的 32 位 C# 编译器和 XNA 程序集。仓库不分发游戏本体或游戏资源。

## 1. 编译插件

在项目根目录打开 PowerShell，将第一行换成你自己的游戏文件路径。命令会在 `build` 下创建独立目录，不会修改游戏目录。

```powershell
$client = 'C:\Program Files (x86)\Steam\steamapps\common\Terraria\Terraria.exe'
$ErrorActionPreference = 'Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_32'
$refs = foreach ($name in 'Microsoft.Xna.Framework','Microsoft.Xna.Framework.Game','Microsoft.Xna.Framework.Graphics') {
    $dll = Join-Path $gac "$name\v4.0_4.0.0.0__842cf8be1de50553\$name.dll"
    if (!(Test-Path -LiteralPath $dll)) { throw "Missing XNA library $name" }
    "/r:$dll"
}
if ([Reflection.AssemblyName]::GetAssemblyName($client).Version.ToString() -ne '1.4.6.2') {
    throw 'Expected Terraria 1.4.6.2'
}
$dir = Join-Path $PWD ('build\' + [Guid]::NewGuid().ToString('N'))
$null = New-Item -ItemType Directory -Path $dir
$flags = @('/nologo','/platform:x86','/optimize+','/codepage:65001',
           '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Core.dll') + $refs
& $csc @flags /target:library "/r:$client" "/out:$dir\TerrariaPanel.dll" .\src\Workshop.cs
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item -LiteralPath .\plugin\Terraria.exe.config -Destination $dir
$dir
```

安装只需复制 `$dir` 下的 **TerrariaPanel.dll** 和 **Terraria.exe.config**。运行测试后，目录内还会出现模拟程序，切勿将整个构建目录拷入游戏目录。

## 2. 离线检查

在同一个 PowerShell 会话继续执行。测试会在新建的构建目录中读写并清理测试快捷键配置。请勿把测试程序指向正在使用的插件目录。

```powershell
foreach ($suite in 'Check','UiTest','MultiplayerTests','GameLoop') {
    $sources = @(".\tests\$suite.cs")
    if ($suite -in 'Check','UiTest') { $sources += '.\tests\Fixture.cs' }
    $name = if ($suite -eq 'GameLoop') { 'Terraria' } else { $suite }
    & $csc @flags /target:exe "/out:$dir\$name.exe" @sources
    if ($LASTEXITCODE) { throw "Compile failed ($suite)" }
}
Push-Location -LiteralPath $dir
try {
    foreach ($suite in 'Check','UiTest','MultiplayerTests','Terraria') {
        if ($suite -eq 'Terraria') { & "$dir\Terraria.exe" }
        else { & "$dir\$suite.exe" "$dir\TerrariaPanel.dll" "$dir\$suite-preview.png" }
        if ($LASTEXITCODE) { throw "Test failed ($suite)" }
    }
} finally { Pop-Location }
```

| 测试 | 预期结果 | 检查内容 |
| --- | --- | --- |
| Check | 18 项 | 单格写入、输入边界和旧快照拒绝 |
| UiTest | 43 项 | 按钮、选择、翻页和界面渲染 |
| MultiplayerTests | 167 项 | 模拟玩家、模式切换、服务器回传、联机改键 |
| GameLoop | 退出码 0 | 在 XNA 测试窗口内验证插件加载、打开、绘制与关闭 |

测试宿主特意使用文件名 `Terraria.exe` 以模拟游戏启动。它只存在于独立构建目录中，不会启动 Steam 或连接服务器。模拟测试无法验证真实服务器是否接受修改。

## 3. 了解加载方式

游戏启动时，.NET Framework 读取同目录下的 [配置文件](../plugin/Terraria.exe.config)，加载 [插件](../src/Workshop.cs)。插件在窗口就绪后检查应用名、程序集名和版本，再订阅游戏的绘制与更新事件。配置生效时需要同目录的 DLL，卸载时优先移出配置文件。

源码中程序集的旧标题仍带有“单人插件”字样。运行时面板会根据实际模式切换标题。当前版本不支持独立服务端进程。
