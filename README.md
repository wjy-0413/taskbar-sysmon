# TaskbarSysMon

贴在 Windows 任务栏通知区域左侧的 **CPU / 内存 / 磁盘 / 网速 / 电池 实时读数**，只有一个小小的浮层：不挤占任务栏宽度、不遮挡系统图标；显示哪几项自己勾。

![任务栏效果](screenshots/taskbar.png)

![放大细节](screenshots/zoom.png)

## 特性

- **五项指标，按需勾选**：CPU、内存、磁盘（系统盘占用）、网速（↓ 下载 / ↑ 上传）、电池（电量 + 充电闪电）。右键菜单「显示项目」里勾选 / 取消，立刻生效并记住选择。
- **宽度自适应**：1–3 项单列（3 项时自动换成紧凑行高 13px）；4–5 项自动排两列。单列 56 逻辑像素、两列 116 逻辑像素（175% 缩放下 98 / 203 物理像素）。
- **无窗口、无托盘图标**：不占任务栏按钮，不留托盘残留。
- **不抢焦点**：点击读数不会把当前窗口切走。
- **自动跟随**：任务栏位置 / 高度 / DPI 变化、通知区域图标增减、任务栏竖排、自动隐藏时都会重新计算。
- **自动退让**：全屏应用盖住任务栏、开始菜单打开时隐藏，恢复后自动出现。
- **语义配色**：CPU / 内存 / 磁盘 < 70% 绿、70–89% 琥珀、≥ 90% 红；电池方向相反——充电中绿色 + ⚡，< 50% 琥珀，< 20% 红；浅色任务栏主题自动切深色文字。
- **开机自启**：右键菜单一键勾选，写入 `HKCU\...\Run`。

## 使用

从源码编译（无需安装 SDK，用系统自带的 .NET Framework 4.x）：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

生成 `TaskbarSysMon.exe`，双击即运行。也可以直接下载 Release 里的 exe。

| 操作 | 行为 |
| --- | --- |
| 右键读数 | 菜单：显示项目（5 项勾选）/ 开机自启动 / 打开任务管理器 / 退出 |
| 双击读数 | 打开任务管理器 |
| 「显示项目」里点一项 | 勾选 / 取消，菜单保持展开，可连续勾多项；点空白处或按 Esc 关闭 |

![右键菜单](screenshots/menu.png)

### 自定义显示项

- 右键 → 勾选想看的指标，例如只勾「CPU、内存、电池」，就只显示这三项；至少要保留一项。
- 选择存在 exe 同目录的 `settings.ini`（没有这个文件时默认显示 CPU + 内存）：

```ini
# TaskbarSysMon 显示项目：cpu, mem, disk, net, battery
items=cpu,mem
```

也可以直接改这个文件（重启程序生效）。显示顺序固定为 CPU → 内存 → 磁盘 → 网速 → 电池。

五项全开时（两列）：

![五项全开](screenshots/all.png)

## 指标口径

| 指标 | 数据来源 | 说明 |
| --- | --- | --- |
| CPU | `GetSystemTimes` | 两次采样的 (kernel+user−idle)/(kernel+user) 差值，整机 CPU 占用率 |
| 内存 | `GlobalMemoryStatusEx` → `dwMemoryLoad` | 物理内存占用率 |
| 磁盘 | `GetDiskFreeSpaceEx` | 系统盘（Windows 所在盘）已用百分比 = 1 − 可用 / 总量 |
| 网速 | 各「已连接、非回环 / 非隧道」网卡的 IPv4 `BytesReceived / BytesSent` 差分 | 每秒刷新，0.4 / 0.6 轻度平滑；↓ 绿（下载）、↑ 蓝（上传）；K / M / G（1024 进制） |
| 电池 | `GetSystemPowerStatus` | 电量百分比；充电中显示 ⚡ 并转绿；无电池设备显示 `--` |

网速只统计 IPv4 流量，走 IPv6 的流量不计入。

## 可调参数

都在 `src/TaskbarSysMon.cs` 里：

| 参数 | 默认 | 说明 |
| --- | --- | --- |
| `ColumnWidth` / `ColumnGap` | 56 / 4 | 单列逻辑宽度 / 两列之间的间隔 |
| `NormalRowHeight` / `CompactRowHeight` | 18 / 13 | 两行以内的行高 / 三行时的紧凑行高 |
| `CreateFonts()` 字号 | 常规 8.1 / 10.6，紧凑 7.3 / 9.2 | 标签 / 数值字号（逻辑像素） |
| `LevelColor()` 阈值 | 90 / 70 | CPU / 内存 / 磁盘的红色 / 琥珀色分界 |
| `BatteryColor()` 阈值 | 20 / 50 | 电池的红色 / 琥珀色分界 |
| `timer.Interval` | 1000 | 刷新间隔（毫秒） |
| 贴靠间距 | 6 | 与通知区域左边界之间的距离（逻辑像素） |

## 实现要点

- **分层窗口 + `UpdateLayeredWindow`**：每帧在内存位图里画好整块，一次提交给窗口，带抗锯齿和逐像素 Alpha，不闪。
- **全窗口保留 Alpha=1 的底色**：分层窗口中 Alpha=0 的区域不接收鼠标消息，所以视觉上"透明"的地方必须保留 1/255 的不透明度，否则右键点不到。
- **`WS_EX_NOACTIVATE` + `ShowWithoutActivation`**：点击不夺焦点。
- **自身置顶**：`WS_EX_TOPMOST` + 每次定位 `SetWindowPos(HWND_TOPMOST, SWP_NOACTIVATE)`，否则会被任务栏窗口压在下面；右键菜单展开期间不抢 z-order。
- **贴靠算法**：找 `Shell_TrayWnd` → `TrayNotifyWnd`，取其左边界，贴在它左边 6 逻辑像素处，垂直居中；任务栏竖排 / 被全屏遮挡时隐藏。
- **按需采样**：CPU、内存始终采样；磁盘、电池、网速只在对应指标被勾选时才读。
- **只在内容变化时重绘**：把各指标读数 + 选中项 + 主题打成一个 key，key 或矩形变化才重新合成位图，空闲时几乎不占 CPU。
- **菜单保持展开**：.NET 4.8 实测事件顺序是 `ItemClicked → Closing → Closed → Click → MouseUp`，所以在 `ItemClicked` 里直接切换、在 `Closing` 里 `e.Cancel = true`；菜单实例全程复用，不在 `Closed` 里同步 `Dispose`（否则会抛「无法访问已释放的对象」）。
- **配置读写**：`settings.ini` 与 exe 同目录，`items=` 一行写 `cpu,mem,disk,net,battery` 的子集；勾选后立即写盘。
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
- Windows 11 的任务栏结构不同，理论上 `TrayNotifyWnd` 仍是同一路径，但未实测；如果贴靠位置不对，改 `UpdatePlacement()` 即可。
- 需要 .NET Framework 4.x（Win10 1803+ 系统自带）。

## License

MIT
