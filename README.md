# WindowVanisher · 窗口隐身器

> 把任意窗口移出屏幕之外，同时隐藏它的任务栏按钮。单文件、绿色、免安装。

一个只有 50 KB 的 Windows 小工具。选中任意程序窗口，一键把它挪到屏幕可视范围之外，并从任务栏上抹掉——但它并没有被最小化，程序依然照常运行。需要时可以一键精确还原到原来的位置、尺寸和窗口状态。

![界面预览](screenshot.png)

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
![Platform](https://img.shields.io/badge/platform-Windows%207%2B-lightgrey)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.0%2B-512BD4)

---

## 它解决什么问题

有些窗口你既不想关掉，也不想让它碍眼：

- 挂机脚本、下载器、常驻小工具的主窗口，常年摆在桌面上占地方
- 演示或录屏时，某些窗口不想被拍到
- 老板键场景：不想让别人在任务栏上一眼看到某个程序开着
- 有些程序关掉就退出，但最小化又还在任务栏上挂着

普通的"最小化"解决不了——任务栏按钮还在，Alt+Tab 也还能翻出来。WindowVanisher 做的是彻底把它从视觉层面摘掉。

## 功能特性

- **一键隐身**：窗口移出屏幕 + 任务栏按钮消失 + Alt+Tab 列表里不再出现
- **准星拾取**：点「拾取窗口」，鼠标移到目标窗口上单击即可选中，不用在列表里翻找
- **精确还原**：还原隐身前的坐标、尺寸、窗口样式，连"原来是最小化/最大化"都记得
- **窗口列表**：自动枚举当前所有可见顶层窗口，显示进程名和 PID，支持按标题/进程名筛选
- **防丢失**：退出时默认自动还原所有窗口，不会出现"关掉工具后窗口再也找不回来"
- **最小化到托盘**：点最小化不再占着任务栏，直接收进系统托盘；双击托盘图标回到主界面，右键可直接「全部恢复」或「退出」
- **绿色单文件**：50 KB 的 exe，不写注册表，不装服务，拷走就能用
- **零依赖**：只用系统自带的 .NET Framework 4.x，Win7 到 Win11 都能跑

## 使用方式

双击 `WindowVanisher.exe` 直接运行，不需要安装。

| 操作 | 说明 |
| --- | --- |
| **◎ 拾取窗口** | 屏幕出现准星，鼠标移到目标窗口上，单击即隐身。按 `Esc` 取消 |
| **列表选中 → 隐身选中窗口** | 也可以从窗口列表里挑一个，双击列表项可快速切换隐身/恢复 |
| **恢复选中窗口** | 把选中的窗口还原到隐身前的位置和状态 |
| **全部恢复** | 一次性还原所有被隐身的窗口 |
| **最小化按钮** | 收进系统托盘，不占任务栏；双击托盘图标回到主界面 |
| **关闭按钮（×）** | 退出程序，并按下面的开关决定是否还原窗口 |
| **退出时自动恢复** | 默认勾选。退出时自动把所有窗口放回来 |

托盘图标的右键菜单提供三个入口：显示主窗口、全部恢复、退出。

界面上的绿色圆点表示窗口正常，灰色圆点加「已隐身」标签表示已被移出屏幕。

## 工作原理

核心只用两个 Win32 API，没有注入、没有 Hook 目标进程：

**1. 隐藏任务栏按钮** —— 修改窗口的扩展样式：

```csharp
int style = GetWindowLong(hWnd, GWL_EXSTYLE);
style = (style | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
SetWindowLong(hWnd, GWL_EXSTYLE, style);
ShowWindow(hWnd, SW_HIDE);      // 隐藏再显示，
ShowWindow(hWnd, SW_SHOWNA);    // 让任务栏重新计算按钮
```

`WS_EX_TOOLWINDOW` 会把窗口标记为工具窗口，任务栏和 Alt+Tab 都不会收录它。改完必须 `SW_HIDE` → `SW_SHOWNA` 刷一次，否则任务栏不会立刻反应。

**2. 移出屏幕** —— 先算出虚拟桌面左边界，把窗口放到边界之外：

```csharp
int x = SystemInformation.VirtualScreen.Left - width - 240;
SetWindowPos(hWnd, IntPtr.Zero, x, y, width, height,
             SWP_NOZORDER | SWP_NOACTIVATE);
```

有些程序会自己把窗口拉回屏幕内，所以移完会重新测一次矩形，如果仍在屏幕范围内，就兜底挪到 `-32000, -32000`。

**3. 还原** —— 隐身时把原来的 `RECT`、`EXSTYLE`、是否最小化/最大化全部存下来，还原时原样写回，再按需 `SW_MAXIMIZE` / `SW_MINIMIZE`。

## 下载

到 [Releases](https://github.com/lasting0001/WindowVanisher/releases) 页面下载最新的 `WindowVanisher.exe`，双击即用。

## 从源码编译

不需要安装任何 SDK，用系统自带的 .NET Framework 编译器直接编：

```bat
build.bat
```

`build.bat` 会自动查找 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`，把 `Program.cs` 编译成 `WindowVanisher.exe`。也可以手动执行：

```bat
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 ^
  /target:winexe /platform:anycpu /optimize+ /win32icon:app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /out:"WindowVanisher.exe" "Program.cs"
```

图标 `app.ico` 由 `make-icon.ps1` 用 System.Drawing 现场绘制生成，改配色或造型后重跑即可。

## 系统要求

- Windows 7 / 8 / 10 / 11（32 位与 64 位均可）
- .NET Framework 4.0 或更高（Win8 之后系统自带，Win7 可能需要单独安装）

## 常见问题

**Q：隐身之后程序会不会被挂起或者停止运行？**

不会。窗口只是被挪到了屏幕之外并改了样式，进程照常跑，后台任务、定时器、下载都不受影响。

**Q：点最小化之后程序去哪了？**

收进了系统托盘（任务栏右下角，可能需要点开「显示隐藏的图标」）。双击托盘图标回到主界面；右键托盘图标可以直接「全部恢复」或「退出」。最小化到托盘的是本工具自己的窗口，不是被你隐身的那些窗口。

**Q：为什么对某些窗口隐身失败？**

如果目标程序是以**管理员权限**运行的，而本工具是普通权限，Windows 的 UIPI 机制会阻止跨权限级别的窗口操作。这时右键 `WindowVanisher.exe` 选「以管理员身份运行」再试即可。

**Q：隐身之后 Alt+Tab 也找不到了，怎么恢复？**

在工具列表里选中它点「恢复选中窗口」，或直接点「全部恢复」。列表里带「已隐身」标签的就是当前被隐藏的窗口。

**Q：误关了工具，窗口还能找回来吗？**

默认勾选了「退出时自动恢复」，正常关闭会自动还原。即使工具被强制结束，窗口也还在——用任务管理器切到那个进程，或者用 Win+方向键把它挪回屏幕内即可。

**Q：为什么不能隐身 UWP 应用（如系统设置）？**

UWP 应用的窗口由系统代理管理，样式修改会被系统拒绝，这类窗口通常也会被自动过滤掉。

## 已知限制

- 无法处理以更高权限运行的窗口（见上文，需以管理员身份运行本工具）
- UWP / 部分带自绘标题栏的现代应用可能不响应样式修改
- 少数会自我校正位置的程序，会被兜底挪到 `-32000, -32000`
- 窗口被隐身期间如果该程序自己重建了窗口，隐身状态会失效

## 许可

本项目基于 [GNU General Public License v3.0](LICENSE) 开源。

你可以自由使用、修改和分发，但如果分发修改后的版本，必须同样以 GPL-3.0 开源并提供源代码。

## 免责声明

本工具通过标准 Win32 API 修改窗口位置与样式，不注入进程、不修改目标程序文件、不窃取任何数据。请自行确认使用场景的合规性，因使用本工具造成的任何后果由使用者自行承担。

## 作者

**Jun.li** ([@lasting0001](https://github.com/lasting0001))

如果这个小工具帮你解决了问题，欢迎点个 Star。
