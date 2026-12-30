# 桌面日历 · DesktopCalendar

把一个重要日期和每天的任务放在 Windows 桌面上。双击日期记下计划，完成一项打个勾，收起后就能看到今天接下来要做的事。

**[Win7 兼容版 ZIP](https://github.com/B1dman/DesktopCalendar/releases/latest/download/DesktopCalendar-Win7.zip) · [下载 Windows 便携版 ZIP](https://github.com/B1dman/DesktopCalendar/releases/latest/download/DesktopCalendar-Windows.zip) · [版本说明与校验值](https://github.com/B1dman/DesktopCalendar/releases/latest)** · [使用说明](#第一次使用) · [反馈问题](#反馈与贡献) · [MIT 许可](LICENSE)

<table>
<tr><th>展开看整月</th><th>收起看下一件事</th></tr>
<tr><td rowspan="3"><img src="docs/done.png" width="330" alt="月历，顶部是项目交付倒计时，下方是当天的三项任务，第一项已完成"></td>
<td><img src="docs/next.png" width="265" alt="项目交付还有七天，下一项是确认开发排期"></td></tr>
<tr><td><img src="docs/study.png" width="265" alt="考试倒计时和真题练习"></td></tr>
<tr><td><img src="docs/trip.png" width="265" alt="周末旅行倒计时和购票任务"></td></tr>
</table>

三个小卡片是不同的使用示例。当前版本一次显示一个倒计时目标，日常任务可以添加多条。

**未完成任务自动顺延（v1.1.0）** 跨天时，未完成的任务自动移到今天。关机多天或首次升级后打开，也会把过去所有未完成任务移到今天，不复制。已完成任务、未来任务和倒计时日期不变。 例如周五没勾选的「交报告」，周一才开机时只会在周一出现一次。升级前请先退出旧版，备份日程.xml，再将新版程序和随附配置一起解压到原目录。

## v1.2.0 每周重复
双击日期，输入「项目例会」，点亮「一」「三」，保存后每周一、周三都会出现。所选日期是起点，从当天或之后第一个符合条件的日期开始。也可以选「工作日」（周一至周五，不识别调休）或「每天」。
勾选完成只影响当次。漏做几次，今天只显示一条。点任务文字后可跳过一次，或结束本次及以后。重复按日期安排，不设响铃时间。

![周一、周三重复的项目例会](docs/weekly.png)

Windows 7 兼容版以 .NET Framework 3.5.1 为目标，请确保该系统功能已启用，保留与程序同目录的 DesktopCalendar.exe.config。常规版使用 .NET Framework 4.x。兼容版已在当前 Windows 环境做功能与桌面测试，尚未在 Windows 7 实机验证。

## 第一次使用

1. 从仓库首页的 [Releases](https://github.com/B1dman/DesktopCalendar/releases/latest) 打开最新版本，在 **Assets** 下按系统选择 `DesktopCalendar-Windows.zip` 或 `DesktopCalendar-Win7.zip`。带有 `Source code` 字样的文件是源码包。
2. 将压缩包完整解压到自己有写入权限的固定文件夹，例如 `D:\Apps\DesktopCalendar`。请勿直接在压缩包内运行。
3. 双击 `DesktopCalendar.exe`。按 **Win + D** 回到桌面，在主屏幕右下角找到日历。程序不占任务栏，通知区域里有日历图标。
4. 双击今天，输入第一条任务，按 **Enter** 保存。点击顶部山景，写下目标名称，选日期并保存。

已在 Windows 10 64 位桌面测试。使用系统自带的 .NET Framework 4.x 与资源管理器桌面。其他 Windows 版本、第三方桌面和多屏布局尚未完整验证。

## 从计划到完成

例如，周五要交付项目。点击山景，把目标设为“项目交付”，选周五。双击今天，填入“敲定项目方案”。再点 **＋**，追加“确认开发排期”。第一项勾选后，收起卡片会显示第二项。

<p><img src="docs/new.png" width="365" alt="添加任务并选择日期"> <img src="docs/chosen.png" width="365" alt="设置项目交付倒计时"></p>

| 想做什么 | 操作 |
| --- | --- |
| 查看某天、切换月份 | 单击日期，点左右箭头翻月。点“今天”跳回当天 |
| 增加任务 | 双击日期，或选中日期后点 **＋**。托盘图标也可双击添加 |
| 完成或撤销 | 点任务左侧方框，再点一次恢复。超过四条时，在列表上滚动鼠标滚轮 |
| 改内容、改期、删除 | 点击任务文字。修改后保存，或点“删除”再确认 |
| 修改或移除倒计时 | 点顶部山景进入编辑。到期显示“今天”，过期显示已过天数 |
| 展开和收起 | 点击小卡片临时浮到窗口上方。点日历外面或顶部“收起”回到桌面角落 |
| 调整位置、置顶 | 右键日历或卡片，可切换左右下角。勾选“始终置顶”后，收起时也会浮在其他窗口上方 |
| 开机自动运行 | 右键勾选“登录后自动启动”。换目录前先取消，移动后再勾选 |
| 退出 | 右键日历或托盘图标，选择“退出桌面日历” |

**卡片显示的是今天的待办。** 它按照任务记录顺序显示第一条未完成任务，即使你刚才浏览的是其他日期。全部勾选后会显示“今日任务已完成”。月历上的小圆点表示当天有任务或倒计时目标。

## 数据、备份与升级

日程保存在程序目录下的 `日程.xml`，前一版为 `日程.xml.bak`。文件是明文，包含任务、目标和部分显示偏好。程序不需要账号，不联网同步。请勿将日程文件上传到公开仓库或贴进 Issue。

- **备份**：先退出程序，把 `日程.xml` 复制到其他位置。自动备份会随保存更新，不能代替长期备份。
- **恢复**：先退出并另存当前文件，再将备份复制回目录并命名为 `日程.xml`。
- **升级**：先退出，备份数据，将程序和随附配置一起解压到原目录，保留日程.xml。旧版如叫“桌面日历.exe”，请先取消其自启动，再在新版中重新启用。
- **卸载**：取消登录后自动启动，退出，备份需要保留的数据后移除程序文件夹。

## 常见问题

**双击程序没弹出窗口？** 它默认嵌在桌面上。按 Win + D，检查主屏幕两个下角以及托盘隐藏图标。同一用户会话只运行一个实例。

**保存失败？** 先检查解压目录能否写入。退出后将程序和数据一起移动到个人可写文件夹。

**为什么收起后被窗口挡住？** 这是默认行为。需要常驻时，右键勾选“始终置顶”。

## 从源码构建

在 64 位 Windows 的 PowerShell 中进入项目根目录，运行以下命令。构建脚本使用 .NET Framework 自带的 C# 编译器，不需要安装 NuGet 包。

```powershell
.\build.ps1
```

脚本先运行日程读写、任务进度、日期切换和倒计时测试，再生成 `build\DesktopCalendar.exe`。如需验证窗口遮挡、收起动画和临时置顶，可在可交互的 Windows 桌面运行 `.\build.ps1 -DesktopTest`。测试使用独立文件，会短暂显示测试窗口。

| 文件 | 用途 |
| --- | --- |
| [src/Desk.cs](src/Desk.cs) | 桌面嵌入、月历绘制、收起动画、托盘和本地存储 |
| [src/Editor.cs](src/Editor.cs) | 任务与倒计时编辑窗口、日期选择器 |
| [tests/CalendarTests.cs](tests/CalendarTests.cs) | 功能测试和桌面交互测试 |

如需同时构建 Win7 版，解压 NuGet 包 Microsoft.NETFramework.ReferenceAssemblies.net35 1.0.3，将包内 build\.NETFramework\v3.5 的绝对路径传给 `-Net35`。将生成的 DesktopCalendar-Win7.exe 和对应的 .exe.config 一起分发，改名时保持文件名匹配。

## 反馈与贡献

遇到问题或想改界面，欢迎[提交 Issue](https://github.com/B1dman/DesktopCalendar/issues/new)。请说明你想完成什么、实际发生了什么，并附上 Windows 版本、显示缩放比例和复现步骤。截图请遮住私人日程。也欢迎提交 Pull Request。

本项目使用 [MIT License](LICENSE)。
