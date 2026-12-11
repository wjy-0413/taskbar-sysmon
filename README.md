# TaskbarSysMon

贴在 Windows 任务栏通知区域左侧的 **CPU / 内存 实时读数**，只有一个很小的浮层，不挤占任务栏宽度、不遮挡系统图标。

![任务栏效果](screenshots/taskbar.png)

![放大细节](screenshots/zoom.png)

## 特性

- **极窄**：默认 56×36 逻辑像素（175% 缩放下 = 98×63 物理像素），贴在 `^` 箭头左侧 10px
- **无窗口、无托盘图标**：不占任务栏按钮，不留托盘残留
- **不抢焦点**：点击读数不会把当前窗口切走
- **自动跟随**：任务栏位置 / 高度 / DPI 变化、任务栏竖排、自动隐藏时都会重新计算
- **自动退让**：全屏应用盖住任务栏、开始菜单打开时分隐藏，恢复后自动出现
- **语义配色**：< 70% 绿、70–89% 琥珀、≥ 90% 红；浅色任务栏主题自动切深色文字
- **开机自启**：右键菜单一键勾选，写入 `HKCU\...\Run`

## 使用

从源码编译（无需安装 SDK，用系统自带的 .NET Framework 4.x）：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

生成 `TaskbarSysMon.exe`，双击即运行。也可以直接下载 Release 里的 exe。

| 操作 | 行为 |
| --- | --- |
| 双击读数 | 打开任务管理器 |
| 右键读数 | 菜单：开机自启动 / 打开任务管理器 / 退出 |

![右键菜单](screenshots/menu.png)

同一时刻只运行一个实例（互斥量保护），重复双击不会叠出第二个。

## 可调参数

都在 `src/TaskbarSysMon.cs` 里：

| 参数 | 默认 | 说明 |
| --- | --- | --- |
| `LogicalWidth` / `LogicalHeight` | 56 / 36 | 逻辑像素尺寸 |
| `CreateFonts()` 字号 | 8.1 / 10.6 | 标签 / 数值字号 |
| `LevelColor()` 阈值 | 90 / 70 | 红色 / 琥珀色分界 |
| `timer.Interval` | 1000 | 刷新间隔（毫秒） |
| 贴靠间距 | 10 | 与通知区域左边界之间的距离 |

## 实现要点

- **分层窗口 + `UpdateLayeredWindow`**：每帧在内存位图里画好整块，一次提交给窗口，带抗锯齿和逐像素 Alpha，不闪。
- **全窗口保留 Alpha=1 的底色**：分层窗口中 Alpha=0 的区域不接收鼠标消息，所以视觉上"透明"的地方必须保留 1/255 的不透明度，否则右键点不到。
- **`WS_EX_NOACTIVATE` + `ShowWithoutActivation`**：点击不夺焦点。
- **自身置顶**：`WS_EX_TOPMOST` + 每次定位 `SetWindowPos(HWND_TOPMOST, SWP_NOACTIVATE)`，否则会被任务栏窗口压在下面。
- **贴靠算法**：找 `Shell_TrayWnd` → `TrayNotifyWnd`，取其左边界，再按任务栏方向（上下左右）换算浮层矩形；同时用 `MonitorFromWindow` 取工作区做越界保护。
- **数据来源**：CPU 用 `GetSystemTimes` 两次采样差值；内存用 `GlobalMemoryStatusEx` 的 `dwMemoryLoad`。
- **只在数值变化时重绘**：`valueChanged || rectChanged || dpiChanged` 才重新合成位图，空闲时几乎不占 CPU。
- **异常兜底**：`SetUnhandledExceptionMode(CatchException)` + `ThreadException` / `UnhandledException` 写 `startup.log`，桌面常驻组件不会因为一次点击崩掉。

## 目录

```
├── src/TaskbarSysMon.cs     单文件实现（WinForms + GDI+）
├── build.ps1                csc 编译脚本（无需 SDK）
├── tools/cap.cs             调试工具：DPI 感知的屏幕截图
├── tools/click.cs           调试工具：DPI 感知的鼠标点击
└── screenshots/             README 用图
```

`tools/` 里的两个小工具用于在 175% 缩放下精确验证位置与点击，非程序运行所需。

## 兼容性

- 在 **Windows 10 22H2（19045）/ 2560×1600 @175%** 实测通过。
- Windows 11 的任务栏结构不同，理论上 `TrayNotifyWnd` 仍是同一路径，但未实测；如果贴靠位置不对，改 `MeasureTaskbarRect()` 即可。
- 需要 .NET Framework 4.x（Win10 1803+ 系统自带）。

## License

MIT
