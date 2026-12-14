# Agilent / Keysight 34410A GPIB 演示（C#）

通过 **GPIB + Keysight VISA.NET** 连接 Agilent/Keysight **34410A** 数字万用表，完成：打开会话 → `*IDN?` 识别 → 配置直流电压（DCV）→ 读取一次测量值 → 干净关闭。

## 环境要求

| 项目 | 说明 |
|------|------|
| 操作系统 | **Windows 10/11**（64 位）。VISA / GPIB 驱动面向 Windows。 |
| .NET SDK | **.NET 8 SDK**（或更高，能编译 `net8.0` 即可） |
| IO 库（必装） | **Keysight IO Libraries Suite 2025 Update 1 或更新** |
| 硬件 | GPIB 控制器 + 34410A，线缆连接正常 |

### 为何需要 Keysight IO Libraries？

本示例 NuGet 包：

- `KeysightTechnologies.Visa`（当前锁定 **18.6.6**）
- 会自动引入 `IviFoundation.Visa`

这些包只提供 **.NET API**；真正的 GPIB/VISA 运行时由本机安装的 **Keysight IO Libraries Suite** 提供。  
**2025 Update 1 之前的 IO Libraries 与 Modern .NET（.NET 6+）NuGet 引用不兼容。**

下载： [Keysight IO Libraries Suite](https://www.keysight.com/find/iosuite)

安装后可用托盘图标打开 **Connection Expert**，确认能看到 34410A。

> 备选：若你使用 **NI-VISA**，可改用 NuGet `NationalInstruments.Visa` + `IviFoundation.Visa`，API 同属 IVI VISA.NET 风格；本仓库示例以 Keysight 包为准。

## 配置 GPIB 地址

VISA 资源字符串格式：

```text
GPIB<板卡号>::<主地址>::INSTR
```

示例：`GPIB0::22::INSTR` 表示板卡 0、仪器主地址 22。

### 如何确认地址？

1. 打开 **Keysight Connection Expert**
2. 找到 34410A 条目，复制其 **VISA Address**
3. 也可在仪器前面板查看/设置 GPIB 主地址（常见出厂为 22）

### 本程序如何传入地址？

优先级从高到低：

1. 命令行：`--resource` / `-r`，或直接跟一个资源字符串参数  
2. 环境变量：`AGILENT_34410A_VISA`  
3. 默认：`GPIB0::22::INSTR`

```powershell
# 方式 A：位置参数
dotnet run --project .\Agilent34410A.Demo.csproj -- GPIB0::10::INSTR

# 方式 B：显式选项
dotnet run --project .\Agilent34410A.Demo.csproj -- --resource GPIB0::22::INSTR

# 方式 C：环境变量（PowerShell）
$env:AGILENT_34410A_VISA = "GPIB0::22::INSTR"
dotnet run --project .\Agilent34410A.Demo.csproj
```

## 编译与运行

在 **已安装 IO Libraries 的 Windows 机器**上：

```powershell
cd demos\Agilent34410A
dotnet restore
dotnet build
dotnet run -- --resource GPIB0::22::INSTR
```

成功时大致输出：

```text
VISA 资源字符串: GPIB0::22::INSTR
正在打开会话...
会话已打开。

*IDN? → Agilent Technologies,34410A,...
已发送: CONF:VOLT:DC
READ?  → 0.000123456 V (DC)

测量完成。
会话已关闭。
```

查看帮助：

```powershell
dotnet run -- --help
```

## 演示流程（SCPI）

| 步骤 | 命令 | 作用 |
|------|------|------|
| 识别 | `*IDN?` | 读取厂家/型号/序列号/固件 |
| 配置 | `CONF:VOLT:DC` | 配置为直流电压测量（自动量程） |
| 读取 | `READ?` | 触发并返回一次读数（伏特） |

输入端请接好被测直流信号；开路时读数接近 0 或噪声也属正常。

## 项目结构

```text
demos/Agilent34410A/
├── Agilent34410A.Demo.csproj   # net8.0 + KeysightTechnologies.Visa
├── Program.cs                  # 打开/识别/配置/读取/关闭
└── README.md                   # 本文档
```

## 常见问题

**打开会话失败 / NativeVisaException**  
- Connection Expert 中是否列出仪器？  
- 板卡号、主地址是否与资源字符串一致？  
- 是否已装 **IO Libraries 2025 Update 1+**？  
- GPIB 线、终端电阻、地址冲突？

**找不到 VISA / 程序能编译但不能运行**  
- NuGet 不能替代 IO Libraries；必须在本机安装 Suite。

**想改成 NI-VISA**  
- 安装 NI-VISA，将包换成 `NationalInstruments.Visa`，并把 `using Keysight.Visa` 改为 `using NationalInstruments.Visa`（`ResourceManager` / 会话类型同属 VISA.NET）。

## 许可说明

示例代码仅用于学习与联调。Keysight / NI 相关库与驱动请遵守各自许可协议。
