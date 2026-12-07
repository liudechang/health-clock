# 健康呵护闹钟

面向 Windows 10 / Windows 11 的久坐健康提醒工具。每小时在屏幕右下角弹出提醒卡片，引导你起身走动、远眺放松、喝水与拉伸，避免长时间保持同一姿势。

## 功能

- 默认每 60 分钟提醒一次，休息 5 分钟，间隔与时长均可调整
- 提醒卡片不抢占输入焦点，提供「开始休息」「推迟 10 分钟」「跳过」三种处理
- 休息倒计时显示剩余时间与进度，可提前结束
- 活动清单可自定义增删改与启停，每次随机展示两条建议
- 全屏、演示、会议或长时间无操作时自动跳过提醒
- 支持工作时间段（含跨午夜）与仅工作日提醒
- 托盘菜单提供下次提醒时间、今日统计、暂停/恢复、立即休息与设置
- 随 Windows 登录自动启动，单实例运行
- 配置与统计按当前用户存储，无需管理员权限

## 系统要求

- Windows 10 或 Windows 11（x64）
- 安装包与便携包均为自包含发布，无需安装 .NET 运行时

## 下载与安装

从 [Releases](../../releases/latest) 下载以下文件：

| 文件 | 说明 |
|---|---|
| `HealthClock-Setup-1.0.1.exe` | 标准安装包，安装到当前用户目录并创建开始菜单快捷方式 |
| `HealthClock-1.0.1-portable.zip` | 便携包，解压后直接运行 `HealthClock.exe` |
| `HealthClock-CodeSigning.cer` | 自签名代码签名证书，用于校验发布者 |
| `SHA256SUMS.txt` | 安装包与便携包的 SHA256 校验值 |

### 代码签名说明

本项目使用自签名证书对主程序与安装包签名，**未使用商业代码签名证书**。Windows SmartScreen 仍可能提示「未知发布者」，这是自签名证书的固有限制，不代表文件被篡改。

如需让系统识别发布者，可将 `HealthClock-CodeSigning.cer` 导入「受信任的根证书颁发机构」（需要管理员权限）：

```powershell
certutil -addstore root .\HealthClock-CodeSigning.cer
```

安装前建议先用 `SHA256SUMS.txt` 校验文件完整性：

```powershell
Get-FileHash .\HealthClock-Setup-1.0.1.exe -Algorithm SHA256
```

## 使用

1. 启动后程序常驻任务栏通知区域，图标为绿色时钟。
2. 右键图标打开菜单；双击图标打开设置。
3. 设置窗口包含「基础设置」「工作时间」「活动清单」三个页签，保存后立即生效。
4. 配置文件位于 `%APPDATA%\HealthClock\settings.json`，日志位于 `%APPDATA%\HealthClock\logs`。

## 卸载

- 通过「设置 → 应用」或开始菜单中的卸载入口移除；
- 便携包直接删除解压目录，并在托盘菜单退出程序；
- 卸载会同时删除当前用户的开机自启注册表项 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\HealthClock`。

## 从源码构建

需要 .NET 8 SDK 与 Inno Setup 6。

```powershell
dotnet build .\src\HealthClock\HealthClock.csproj -c Release
dotnet publish .\src\HealthClock\HealthClock.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false -o .\dist
```

生成安装包：

```powershell
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" .\installer\HealthClock.iss
```

## 项目结构

```text
src/HealthClock/
  Forms/        托盘上下文、提醒卡片、设置窗口
  Models/       配置、活动与枚举
  Services/     配置存储、调度、免打扰、开机自启、统计与日志
installer/      Inno Setup 安装脚本
scripts/        图标生成脚本
```

## 许可证

[MIT](LICENSE)
