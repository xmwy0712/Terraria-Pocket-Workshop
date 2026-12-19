<div align="center">

# 随身工坊 Pocket Workshop

按 <kbd>/</kbd> 打开背包面板，选中一格物品，输入你想要的数量。

[![下载正式版 v1.0.0](https://img.shields.io/badge/%E4%B8%8B%E8%BD%BD%E6%AD%A3%E5%BC%8F%E7%89%88-v1.0.0-2ea44f?style=for-the-badge)](https://github.com/xmwy0712/Terraria-Pocket-Workshop/releases/latest/download/TerrariaPanel-v1.0.0-win-x86.zip)

适用于 **Windows Steam 原版 Terraria 1.4.6.2**

[快速安装](#快速安装) · [操作指南](#操作指南) · [构建与测试](docs/BUILD.md) · [版本记录](https://github.com/xmwy0712/Terraria-Pocket-Workshop/releases)

</div>

<p align="center">
  <img src="docs/multiplayer.png" alt="多人模式面板，左侧选中木材，右侧显示数量调整按钮，底部是角色辅助开关" width="752">
  <br><sub>多人模式预览 · 使用模拟背包渲染</sub>
</p>

> [!IMPORTANT]
> 请在自己的世界或获得许可的合作世界中使用。当前版本通过了离线模拟测试，尚未在真实联机服务器上验证。服务器可能拒绝或还原修改。

## 快速安装

1. **下载** [TerrariaPanel-v1.0.0-win-x86.zip](https://github.com/xmwy0712/Terraria-Pocket-Workshop/releases/latest/download/TerrariaPanel-v1.0.0-win-x86.zip)，完全退出游戏。
2. **放入文件**。在 Steam 库右键 Terraria，选择「管理 → 浏览本地文件」。将 ZIP 里的 `TerrariaPanel.dll` 和 `Terraria.exe.config` 解压到 `Terraria.exe` 旁边。
3. **打开面板**。从 Steam 正常启动游戏，进入世界后按 <kbd>/</kbd>。无需额外启动器。

> [!WARNING]
> 如果目录已有其他来源的 `Terraria.exe.config`，请先备份并核对内容，避免直接覆盖。物品修改会随游戏保存，建议先备份角色。

## 操作指南

例如，第 1 格和第 16 格都有木材。选择第 16 格，输入 `73`，按 <kbd>Enter</kbd>，只会把第 16 格改成 73。可输入的范围是 1 到该物品的堆叠上限。

| 操作 | 快捷键 |
| --- | --- |
| 打开或关闭 | <kbd>/</kbd> 或小键盘除号 |
| 选择物品、翻页 | <kbd>↑</kbd> <kbd>↓</kbd> 选格，<kbd>←</kbd> <kbd>→</kbd> 翻页 |
| 输入数量、填入上限 | 数字键输入，<kbd>End</kbd> 填入最大值 |
| 应用、撤销最近一次操作 | <kbd>Enter</kbd> 应用，<kbd>Z</kbd> 撤销 |
| 刷新背包、关闭面板 | <kbd>R</kbd> 刷新，<kbd>Esc</kbd> 关闭 |

点击右上角 **改键**，按一个新键即可保存。按 <kbd>Esc</kbd> 取消，或点击「恢复默认」。设置保存在游戏目录的 `TerrariaPanel.hotkey.ini`。

## 功能对照表

| 功能 | 单人世界 | 多人合作世界 |
| --- | --- | --- |
| 打开与关闭面板 | 支持 | 支持 |
| 改键 | 支持 | 支持 |
| 选格修改数量 | 支持 | 支持，仅限本地角色的指定格 |
| 撤销 | 支持 | 支持，仅针对本地角色的改动 |
| 免伤、生命、魔力、呼吸、飞行 | 支持 | 五项仅作用于本地角色 |
| 锁时 | 支持，固定世界时间与昼夜 | 不可用，由服务器决定 |
| 模式提示 | 顶栏显示“单人模式” | 顶栏显示“多人模式”，底部显示联机提示 |

切换角色、世界或模式时，面板会清空撤销记录并关闭辅助开关。联机时插件沿用游戏自身的同步流程，修改只针对本地角色。

## 常见问题

<details>
<summary>按 / 没有反应怎么办？</summary>

确认游戏版本为 Windows Steam 原版 1.4.6.2，两个文件与游戏主程序在同一目录。进入世界后关闭聊天和文字输入框。角色死亡时、菜单中或专用服务器进程内无法打开面板。若忘记自定义按键，退出游戏后移走热键文件可恢复默认。

</details>

<details>
<summary>为什么有时无法修改或撤销？</summary>

背包操作仍在进行时，请等待片刻再试。如果物品已移动、已消耗或被服务器更新，插件会拒绝旧操作。按 <kbd>R</kbd> 刷新后重新选择。

</details>

## 卸载

退出游戏，先移走本插件的 `Terraria.exe.config`，再移走 `TerrariaPanel.dll`。只移走 DLL 可能导致游戏无法启动。若安装前有配置备份，请恢复原文件。热键文件可保留供下次使用。

[插件源码](src/Workshop.cs) · [构建与离线测试](docs/BUILD.md) · [反馈问题](https://github.com/xmwy0712/Terraria-Pocket-Workshop/issues)