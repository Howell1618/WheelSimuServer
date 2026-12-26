# 盘魔 WheelSimu：Windows 下载与安装 / Windows setup

| 下载 / Download | 用途 / What it is |
| --- | --- |
| [盘魔 Windows 服务端 7.0.1.16 x64（ZIP）](https://raw.githubusercontent.com/Howell1618/WheelSimuServer/windows-downloads/downloads/WheelSimuServer-7.0.1.16-net472-x64.zip) | 最新 x64 版（.NET Framework 4.7.2，vJoy 2.2.2.0） / Latest x64 build, including TCP, UDP, Bluetooth and WebRTC |
| [旧版 Windows 服务端 7.0.1.6（ZIP）](https://raw.githubusercontent.com/Howell1618/WheelSimuServer/windows-downloads/downloads/WheelSimuServer-7.0.1.6-Windows.zip) | 历史版本，保留用于回退 / Previous version retained for rollback |
| [vJoy 2.2.2.0 安装包（EXE）](https://raw.githubusercontent.com/Howell1618/WheelSimuServer/windows-downloads/downloads/vJoySetup_v2.2.2.0_Win10_Win11.exe) | Windows 10/11 虚拟手柄驱动；已安装 vJoy 2.2.2.0 则可跳过 / Virtual joystick driver; skip if vJoy 2.2.2.0 is already installed |

## 中文步骤

1. **安装并设置 vJoy。** 在 Windows 电脑运行 vJoy 安装包，若已装好 vJoy 2.2.2.0 则跳过安装。在开始菜单打开 **Configure vJoy**，启用一个设备（例如 Device 1），勾选 **X、Y、Z、Rx、Ry**，按钮数至少设为 **2**，点 **Apply**。不必为本应用关闭驱动签名或更改 Windows 安全设置。
2. **启动 Windows 服务端。** 关闭旧版，把新版 ZIP 完整解压到独立文件夹（不要覆盖旧版 DLL），保持 EXE 和 DLL 在同一目录，运行 `WheelSimu Server.exe`。选择刚启用的 vJoy 设备，启动 Wi‑Fi 服务。新版为 x64，要求 Windows 10/11 x64、.NET Framework 4.7.2 或更高版本及 [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。不需要 .NET 10。
3. **连接手机。** 确保手机和电脑在同一个可信局域网。在盘魔里搜索电脑并选择它；如果搜不到，手动输入电脑的局域网 IPv4 地址，并选择与电脑一致的 TCP 或 UDP（默认 TCP 5050、UDP 5051）。若 Windows 防火墙询问，只对专用网络放行。不要在路由器上把端口映射到公网。
4. **先测试，再开游戏。** 电脑按 Win+R，输入 `joy.cpl`，打开 vJoy 的属性并测试转向、踏板与按钮。在游戏控制设置里再绑定这些轴。轴对应：X 转向、Y 油门、Z 刹车、Rx 手刹、Ry 离合。

## English setup

1. **Install and configure vJoy.** Run the vJoy 2.2.2.0 installer if that version is not already installed. Open **Configure vJoy**, enable a device such as Device 1, select **X, Y, Z, Rx, Ry**, set at least **2 buttons**, and apply.
2. **Start the Windows companion.** Close the previous server and extract the entire new ZIP into a separate folder; do not overwrite older DLLs. Run `WheelSimu Server.exe`, select the vJoy device, and start its Wi‑Fi server. The new x64 build requires Windows 10/11 x64, .NET Framework 4.7.2 or later, and [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/). .NET 10 is not required.
3. **Connect your Android phone.** Put both devices on the same trusted local network. Select the PC in WheelSimu, or enter its LAN IPv4 address manually and match the PC's TCP/UDP mode (defaults: TCP 5050, UDP 5051). Allow access on private networks only.
4. **Test before opening a game.** Run `joy.cpl` and test the vJoy device. Then map the controls in your game. X = steering, Y = throttle, Z = brake, Rx = handbrake, Ry = clutch.

## 网页版 / Web controller

7.0.1.16 同时保留 TCP、UDP、蓝牙和局域网 WebRTC。网页端（包括 iPhone Safari）请打开 [WheelSimu Web](https://wangcanhao-cmd.github.io/OpenAI-Pub/wheelsimu/?v=70221-r22)，按新版 ZIP 内的 README.txt 完成配对和连接。不要将配对二维码分享给他人。首次配对须按指南核对电脑证书；如果使用证书信任方式，请只信任自己的电脑。

7.0.1.16 retains TCP, UDP, Bluetooth and LAN WebRTC. For the [Web controller](https://wangcanhao-cmd.github.io/OpenAI-Pub/wheelsimu/?v=70221-r22), including iPhone Safari, follow the pairing instructions in README.txt inside the new ZIP. Keep pairing QR codes private and verify the certificate before trusting it.

### 来源与校验 / Sources and checksums

- 7.0.1.16 x64: project release build (2026-12-26 UTC), with official vJoy 2.2.2.0 x64 interface and its x64 .NET wrapper. The ZIP, PE architecture, and byte-for-byte match of the native vJoyInterface.dll to the official SDK were checked; actual vJoy driver output and force feedback remain to be validated on Windows hardware. / 已核对压缩包完整性和 x64 架构；实际驱动输出及力反馈仍待实机验证。
- 7.0.1.6: original binaries from [GitHub Actions build 47063867664](https://github.com/Howell1618/WheelSimuServer/actions/runs/47063867664).
- vJoy: unchanged copy of the installer from the [BrunnerInnovation v2.2.2.0 release](https://github.com/BrunnerInnovation/vJoy/releases/tag/v2.2.2.0). The publisher describes the installer and driver as signed. [vJoy license](./LICENSE-vJoy.txt).
- [SHA-256 checksums for all downloads](./SHA256SUMS.txt). On Windows, use `Get-FileHash <filename> -Algorithm SHA256` in PowerShell. The downloads have been checked for byte integrity.
