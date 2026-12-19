# 盘魔 WheelSimu：Windows 下载与安装 / Windows setup

| 下载 / Download | 用途 / What it is |
| --- | --- |
| [盘魔 Windows 服务端 7.0.1.6（ZIP）](https://raw.githubusercontent.com/Howell1618/WheelSimuServer/windows-downloads/downloads/WheelSimuServer-7.0.1.6-Windows.zip) | 手机端的配套程序 / Companion app for WheelSimu on Android |
| [vJoy 2.2.2.0 安装包（EXE）](https://raw.githubusercontent.com/Howell1618/WheelSimuServer/windows-downloads/downloads/vJoySetup_v2.2.2.0_Win10_Win11.exe) | Windows 10/11 虚拟手柄驱动；仅在尚未安装可用的 vJoy 时安装 / Virtual joystick driver; skip if a working vJoy driver is already installed |

## 中文步骤

1. **安装并设置 vJoy。** 在 Windows 电脑运行 vJoy 安装包，若已装好则跳过安装。在开始菜单打开 **Configure vJoy**，启用一个设备（例如 Device 1），勾选 **X、Y、Z、Rx、Ry**，按钮数至少设为 **2**，点 **Apply**。不必为本应用关闭驱动签名或更改 Windows 安全设置。
2. **启动 Windows 服务端。** 把 ZIP 完整解压到一个文件夹，保持 EXE 和 DLL 在同一目录，运行 `WheelSimu Server.exe`。选择刚启用的 vJoy 设备，启动 Wi‑Fi 服务。标准 Windows 10 22H2 / Windows 11 自带兼容的 .NET Framework；这个 ZIP 不需要 .NET 10。
3. **连接手机。** 确保手机和电脑在同一个可信局域网。在盘魔里搜索电脑并选择它；如果搜不到，手动输入电脑的局域网 IPv4 地址，并选择与电脑一致的 TCP 或 UDP（默认 TCP 5050、UDP 5051）。若 Windows 防火墙询问，只对专用网络放行。不要在路由器上把端口映射到公网。
4. **先测试，再开游戏。** 电脑按 Win+R，输入 `joy.cpl`，打开 vJoy 的属性并测试转向、踏板与按钮。在游戏控制设置里再绑定这些轴。轴对应：X 转向、Y 油门、Z 刹车、Rx 手刹、Ry 离合。

## English setup

1. **Install and configure vJoy.** Run the installer on Windows if you don't already have a working vJoy driver. Open **Configure vJoy**, enable a device such as Device 1, select **X, Y, Z, Rx, Ry**, set at least **2 buttons**, and apply.
2. **Start the Windows companion.** Extract the entire ZIP and keep the EXE and DLLs together. Run `WheelSimu Server.exe`, select the vJoy device, and start its Wi‑Fi server. Standard Windows 10 22H2 and Windows 11 already include a compatible .NET Framework; .NET 10 is not required for this ZIP.
3. **Connect your Android phone.** Put both devices on the same trusted local network. Select the PC in WheelSimu, or enter its LAN IPv4 address manually and match the PC's TCP/UDP mode (defaults: TCP 5050, UDP 5051). Allow access on private networks only.
4. **Test before opening a game.** Run `joy.cpl` and test the vJoy device. Then map the controls in your game. X = steering, Y = throttle, Z = brake, Rx = handbrake, Ry = clutch.

### 来源与校验 / Sources and checksums

- 盘魔服务端 / WheelSimu companion: original binaries from [GitHub Actions build 47063867664](https://github.com/Howell1618/WheelSimuServer/actions/runs/47063867664).
- vJoy: unchanged copy of the installer from the [BrunnerInnovation v2.2.2.0 release](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0). The publisher describes the installer and driver as signed. [vJoy license](./LICENSE-vJoy.txt).
- [SHA-256 checksums for both files](./SHA256SUMS.txt). On Windows, use `Get-FileHash <filename> -Algorithm SHA256` in PowerShell. The downloads were checked for byte integrity; this combination has not been independently tested on a Windows PC in this release pass.
