# ExamOskWatcher - 考试屏幕键盘自动启动工具

## 背景

讯飞考试客户端（`ExamClient_GD.exe`）使用 `--shell-app-SuperLock=1` 参数强制全屏置顶锁定，导致：
- 物理键盘损坏的电脑无法输入账号密码登录
- 自定义悬浮键盘等第三方窗口会被覆盖遮挡
- 系统自带屏幕键盘 `osk.exe` 是唯一不会被考试客户端覆盖的工具

## 解决方案

编写后台监控程序 `ExamOskWatcher.exe`，静默运行，自动检测考试客户端启动并弹出系统屏幕键盘。

## 文件说明

| 文件 | 说明 |
|------|------|
| `ExamOskWatcher.cs` | 后台监控程序源码，检测 `ExamClient_GD.exe` 启动后 3 秒自动启动 `osk.exe` |
| `FloatingKeyboard.cs` | 悬浮键盘源码（备用方案，会被考试客户端覆盖） |
| `copy.ps1` | 文件复制到远程机器的脚本 |
| `setup_task.ps1` | 部署脚本：复制程序 + 创建计划任务 + 启动监控 |

## 工作原理

1. `ExamOskWatcher.exe` 每 2 秒检测一次 `ExamClient_GD.exe` 进程
2. 检测到后等待 3 秒，自动启动 `osk.exe`（Windows 系统屏幕键盘）
3. `osk.exe` 为系统级无障碍工具，优先级高于考试客户端，不会被覆盖
4. 考试进程退出后自动重置状态，下次考试启动时再次触发

## 部署方式

### 方式一：手动部署

1. 将 `ExamOskWatcher.exe` 复制到目标机器
2. 双击运行即可（窗口完全隐藏）

### 方式二：远程批量部署（推荐）

通过 WMI + 计划任务远程部署，确保监控程序运行在用户桌面会话（Session 1）：

```powershell
# 执行部署脚本
powershell -ExecutionPolicy Bypass -File setup_task.ps1
```

`setup_task.ps1` 会自动：
- 复制 `ExamOskWatcher.exe` 到远程机器的 `%LOCALAPPDATA%`
- 创建名为 `ExamOskWatcher` 的计划任务（用户登录时自动启动）
- 立即启动监控程序

## 编译

使用 .NET Framework 自带的 C# 编译器：

```cmd
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:ExamOskWatcher.exe /reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll ExamOskWatcher.cs
```

## 注意事项

- WMI 直接启动的进程运行在 Session 0（服务会话），无法操作用户桌面，必须通过计划任务部署
- `osk.exe` 不会被考试客户端的 SuperLock 覆盖，这是 Windows 系统级保护
- 监控程序完全静默运行，无窗口、无任务栏图标
