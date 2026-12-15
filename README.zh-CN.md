# Driver Focus

**在驾驶位空手长按右键聚焦，点按 Ctrl 从手机或改车店返回。**

**[下载 Driver Focus 1.4.0 · Windows x64](https://github.com/CHampppppppp/driver-focus/releases/download/v1.4.0/Driver-Focus-Setup-win64.zip)** · [English](README.md) · [版本说明](https://github.com/CHampppppppp/driver-focus/releases/latest)

LarpCity 和 VODKA 共用一个离线安装包。**已内置 ViceHook**，装过的玩家会保留原版本。

## 快速上手

1. 退出游戏，解压下载的 ZIP，双击 **DriverFocus.exe**。
2. 把 Larp 或 VODKA 文件夹拖进窗口，查看提示并点击 **安装**。安装器会自动备份按键。
3. 启动游戏，空手坐进驾驶位，对着能用 ↑ 互动的人物或物品按住右键。

**返回** · 点按 ↑ 打开手机，按 Ctrl 退一层。改车店内先停稳并松开 WASD 和空格。

**撤销** · 退出游戏，重新打开安装器，选择同一目录，点击 **撤销安装**。

<details>
<summary>已有旧版、找不到安装器或按键没反应？</summary>

- 已装 DriverKeys 1.3 且按键正常，可以继续使用。旧版压缩包只有插件，请看[手动安装说明](INSTALL.txt)。
- 首次使用请先运行一次游戏生成按键配置，开启原生 MOD 和键盘驾驶。Larp 选有 `controls.ini` 的文件夹，VODKA 选有 `bindings.ini` 的文件夹。
- 缺少 ViceHook 时会自动补齐。撤销安装会保留原有插件、更新过的 ViceHook 和其他插件仍在使用的 ViceHook。
- 如果 VODKA 提示右键冲突，安装会取消所有车型原生的右键瞄准绑定。想改用其他键，可先手动调整 `VehicleAim`。
- 步行、乘客、飞机和未识别的车型不会触发聚焦。刚操作过菜单时，重新起步或等 15 秒再试。
- 核对版本为 LarpCity 1.3.1、VODKA 0.7.4、故事模式构建号 `1794606036`。VODKA 已验证插件初始化，实车效果待确认。0.7.5 仅核对过输入源码。

</details>

[手动安装与兼容性](INSTALL.txt) · [反馈问题](https://github.com/CHampppppppp/driver-focus/issues/new) · [开发与测试](BUILD.md) · [许可](LICENSE) · [鸣谢](NOTICE.md)
