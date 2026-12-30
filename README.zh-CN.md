# DR3 First Person · 丧尸围城 3 第一人称

[English](README.md) · [下载 Windows 64 位版](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest)

在《丧尸围城 3：天启版》中步行时，按 **P** 切换第一人称，再按一次回到第三人称。每次启动游戏默认使用第三人称。

镜头跟随角色的眼睛，减轻步行时的晃动，并在冲刺时为头盔和护目镜留出空间。拿起战术斧头套件或镇暴盾与警棒时，镜头会略微偏移，让开正前方的视野。开车、过场、被抓和倒地时由游戏接管镜头，恢复正常行动后自动回到第一人称。

## 实机截图

| 静止站立 | 步行 | 疾跑 |
| --- | --- | --- |
| [![车库内静止站立](standing.jpg)](standing.jpg) | [![步行走向车库出口](walking.jpg)](walking.jpg) | [![沿街疾跑](sprinting.jpg)](sprinting.jpg) |

点击可查看完整实机画面。驾驶时使用原版跟车镜头，下车恢复步行后自动回到第一人称。

## 一键安装或更新

**v1.2.0 更新了安装器，沿用 v1.1.0 的镜头插件。** 已经在使用 v1.1.0 的玩家无需重装。安装器采用 Windows 原生按钮，默认跟随系统语言，右上角可手动切换简体中文、繁体中文、英语、日语、韩语、俄语、法语、德语、西班牙语和葡萄牙语（巴西）。切换时保留已选目录。目录较长时，悬停可查看完整路径。

关闭游戏，从 [发布页](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest) 下载 **DR3-FirstPerson-v1.2.0-Setup.exe**。确认检测到的游戏目录，点击「一键安装」或「更新 / 修复」。若未找到游戏，点击「浏览…」选择 `deadrising3.exe`。进入单人游戏后，步行时单独按 **P** 切换视角。旧版的 F11 已取消。

安装器使用 Windows 自带的 .NET Framework 4.8，识别 PC 版 1.0.0.6。缺少 ReShade 时会从 [官网](https://reshade.me/) 下载完整插件版 6.8.0，校验 SHA-256 后仅安装 64 位运行库。已有兼容版本可离线安装。遇到未知同名文件、冲突的图形组件或自定义插件目录时，请改用下方手动方式。卸载插件会保留 ReShade、预设和其他模组。

## 手动安装 ZIP

1. 关闭游戏。从 [ReShade 官网](https://reshade.me/#download) 下载标有 **with full add-on support** 的版本，为 `deadrising3.exe` 安装，选择 DirectX 10/11/12。已安装支持完整插件的版本就可以跳过这步。无需下载额外的画面滤镜。
2. 在 [Releases](https://github.com/Nxxccl/DR3-FirstPerson/releases/latest) 下载 **DR3-FirstPerson-v1.2.0-win64.zip**。GitHub 自动生成的 Source code 压缩包只包含源码。
3. 解压后，把 **DR3View.addon64** 放在 `deadrising3.exe` 所在目录。若自定义了 ReShade 插件目录，就放在自定义目录里。只保留一份。
4. 启动游戏，进入单人存档，站在地面上单独按 **P**。按住 Shift 等组合键时请先松开。

卸载时关闭游戏，移除 `DR3View.addon64` 即可。无需替换游戏程序或修改存档。

## 兼容性与已知问题

- 已测试 Windows 64 位游戏 **1.0.0.6** 和支持完整插件的 ReShade **6.8.0**。其他版本尚待验证。插件会检查程序名、窗口类型和游戏代码特征，匹配后才能启用。
- 适用于单人模式，不支持联机合作。
- 部分武器重击时，镜头可能短暂切回第三人称。翻滚、被抓、倒地、驾驶和过场由游戏接管镜头。
- 角色沿用原版动作。部分大型装备仍可能穿模，尤其是**机械龙系列**。使用时可手动按 P 切到第三人称。低头或紧贴墙壁时也可能出现遮挡。
- 瞄准和辅助瞄准沿用游戏原有逻辑。近距离射击时弹着点和准星可能有偏差。建议避免同时加载其他改动镜头的模组。
- P 没反应时，打开 ReShade 的 **Add-ons** 页面，确认列表里有 **DR3 First Person**。可在 `ReShade.log` 中搜索 `DR3 First Person 1.1.0 ready`。如果游戏版本无法识别，镜头会保留第三人称。也请检查其他工具是否占用了 P。

## 从源码编译

需要 Visual Studio 2022 的「使用 C++ 的桌面开发」工作负载、Windows SDK 和 CMake 3.24 或更新版本。在 VS 开发者终端中进入源码目录，运行以下命令。首次配置会下载固定版本的 MinHook 1.3.4 和 ReShade 6.8.0 SDK，并校验 SHA-256。

```powershell
cmake -S . -B build -G "Visual Studio 17 2022" -A x64
cmake --build build --config Release
ctest --test-dir build -C Release --output-on-failure
cmake --install build --config Release --prefix build/package
```

EXE 安装器位于 `build/Release`，手动安装文件位于 `build/package`。CTest 使用模拟姿态和背包数据，不会启动游戏。

## 许可

[MIT](LICENSE) © 2026 Nxxccl。MinHook、HDE 和 ReShade SDK 的许可见[第三方声明](THIRD-PARTY-NOTICES.txt)。游戏本体和 ReShade 运行库需单独安装。本插件为独立开发的非官方模组。
