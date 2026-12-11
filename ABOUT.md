# 关于 WindowVanisher

## 这是什么

WindowVanisher（窗口隐身器）是一个开源的 Windows 桌面小工具，用 C# 写成，编译后是一个 48 KB 的绿色单文件 exe。

它做一件事：**把任意程序窗口移出屏幕可视范围，同时把它的任务栏按钮抹掉**，需要时再原样放回来。

## 为什么做它

Windows 给了窗口三种"不占地方"的方式，但都不够用：

| 方式 | 问题 |
| --- | --- |
| 关闭窗口 | 很多程序关掉就退出，后台任务跟着一起没了 |
| 最小化 | 任务栏按钮还在，Alt+Tab 也还翻得到 |
| 挪到第二块屏 | 得有第二块屏，而且屏幕仍然被占着 |

真实需求往往更刁钻：挂机的下载器主窗口不想看见但必须开着；录屏时某个窗口不能被拍到；不想让别人从任务栏一眼看出某程序在跑。

这类需求本质上要的是"视觉层面的消失"，而不是"程序层面的停止"。WindowVanisher 就是按这个思路做的——**不动进程，只动窗口**。

## 设计取舍

**不做注入、不做 Hook。** 全部功能只用公开的 Win32 API 完成：`SetWindowLong` 改扩展样式，`SetWindowPos` 改位置，`ShowWindow` 刷状态。好处是稳定、可审计、不会被杀软误伤，代价是受 Windows 的 UIPI 限制，管不了更高权限的进程——这个限制被如实写在 README 里，而不是靠提权绕过。

**不写注册表、不驻留服务。** 关掉就彻底干净，符合"绿色工具"的预期。代价是隐身状态不跨进程持久化，所以做了「退出时自动恢复」作为兜底。

**宁可多存一点，还原必须精确。** 隐身时把窗口的 `RECT`、`EXSTYLE`、是否最小化/最大化全部记下来。用户按下恢复，窗口必须回到按下隐身之前的样子，而不是"大概那个位置"。

**用系统自带编译器。** 不引入 MSBuild、不依赖 .NET SDK，`build.bat` 直接调 `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`。任何人拿到源码，双击一下就能编译，不需要配环境。

## 技术要点

- **任务栏按钮消失**：`WS_EX_TOOLWINDOW` 标记为工具窗口 + 清除 `WS_EX_APPWINDOW`，再 `SW_HIDE` → `SW_SHOWNA` 触发任务栏重算
- **移出屏幕**：基于 `SystemInformation.VirtualScreen` 计算虚拟桌面边界，放到边界之外；移完复查矩形，仍在屏内则兜底 `-32000, -32000`
- **准星拾取**：全屏透明覆盖层（`WS_EX_TRANSPARENT` + `WS_EX_NOACTIVATE`）+ 低级鼠标/键盘钩子，单击选中并吞掉该次点击，避免误触目标窗口
- **窗口枚举**：`EnumWindows` 遍历顶层窗口，用 `DwmGetWindowAttribute(DWMWA_CLOAKED)` 过滤掉 UWP 的幽灵窗口，排除自身进程与桌面外壳窗口
- **界面**：纯代码构建的 WinForms，无设计器文件，自绘圆角按钮、渐变标题栏和双行列表项

## 项目结构

```
WindowVanisher/
├── Program.cs        全部源码（约 1100 行，含 Win32 声明、UI、核心逻辑）
├── build.bat         一键编译脚本（调用系统自带 csc.exe）
├── make-icon.ps1     用 System.Drawing 生成 app.ico
├── app.ico           应用图标（6 种尺寸）
├── screenshot.png    界面截图
├── LICENSE           GPL-3.0 全文
├── README.md         使用说明
└── ABOUT.md          本文件
```

## 版本

### v1.0 — 2026-12-11

首个公开版本。

- 窗口隐身：移出屏幕 + 隐藏任务栏按钮 + 从 Alt+Tab 移除
- 准星拾取与窗口列表两种选择方式，支持标题/进程名筛选
- 精确还原位置、尺寸与窗口状态
- 退出时自动恢复全部窗口
- 单文件绿色发布，零安装依赖

## 许可

GNU General Public License v3.0。详见 [LICENSE](LICENSE)。

选择 GPL-3.0 而不是 MIT，是因为这个工具处理的是其他程序的窗口，行为边界应该对使用者完全透明——任何人都能读到源码、确认它到底做了什么、改造成自己需要的样子，并且改造后的版本也必须同样开放。

## 作者

**Jun.li** ([@lasting0001](https://github.com/lasting0001))

问题反馈与功能建议请提 [Issue](https://github.com/lasting0001/WindowVanisher/issues)。
