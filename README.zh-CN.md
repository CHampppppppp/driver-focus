# Driver Focus · GTA 6 驾驶位键鼠插件

**在驾驶位长按鼠标右键聚焦，按 Ctrl 从手机或改车店菜单返回。** 适用于 Windows x64 上的 LarpCity（LARP），无需数字键盘。

**[下载 Driver Focus 1.3 安装包](https://github.com/CHampppppppp/driver-focus/releases/download/v1.3.0/Driver-Focus-1.3.0-win64.zip)** · [English](README.md) · [版本与校验值](https://github.com/CHampppppppp/driver-focus/releases)

| 场景 | 操作 |
| --- | --- |
| 聚焦人物或物品 | 空手时按住 <kbd>鼠标右键</kbd> 至少 0.1 秒，松开停止。 |
| 车内手机 | 点按 <kbd>↑</kbd> 打开手机。左、右 <kbd>Ctrl</kbd> 都能返回，每按一次退一层。 |
| 改车店 | 停稳并松开 WASD 和空格，再点按 <kbd>Ctrl</kbd>。如果没反应，先按一下 <kbd>↓</kbd> 切换菜单选项，再按 Ctrl。 |

## 三步安装

已安装 DriverKeys 1.3 的玩家无需重新安装或修改按键。插件文件名和日志前缀仍沿用 `DriverKeys`。

适配 **LarpCity 1.3.1、支持 LARP 的 ViceHook 0.3.3、GTA VI 故事模式 1.0.2.1**（构建号 `1794606036`）。请开启键盘驾驶，确认正在使用的 Larp 目录里已有 `mods\ViceHook.dll` 和 `controls.ini`。[查看依赖说明](BUILD.md#runtime)，无需安装 Kerosene 菜单。

1. 退出游戏，备份 `controls.ini`。解压安装包，把 `DriverKeys.asi` 放进 `mods`，和 `ViceHook.dll` 放在一起。
2. 打开 `controls.ini`，找到原来的 `dpad_up` 和 `cancel` 两行，分别在末尾加上 `0x86` 和 `0x87`，保留已有按键。下面是 Classic PC 的示例。

   ```ini
   dpad_up = UP, T, 0x86
   cancel = BACKSPACE, 0x87
   ```

   如果原来是 `cancel = none`，就改成 `cancel = 0x87`。每个动作只保留一行。F23、F24 是插件使用的中间键，无需手动按，也请避免将它们设为全局快捷键。
3. 用键鼠模式重启游戏，在 `mods\ViceHook.log` 中搜索 `[DriverKeys] 1.3 ready`。坐进 Banshee 的驾驶位，打开手机，按 Ctrl 试一下。

**卸载** · 退出游戏，移走 `mods\DriverKeys.asi`，撤销两处按键修改。如果原来是 `none`，记得改回去。

## 常见问题

- **日志里没有插件？** 核对实际启动目录和 ViceHook 版本。游戏构建号不匹配时，插件会停用。
- **操作菜单以后右键没反应？** 重新起步或等 15 秒，松开右键再按住。手机、剧情镜头、切出窗口都会中断聚焦。具体能否互动由游戏决定。
- **日志显示 sent，按键仍无效？** 切换按键方案或用 F10 保存后，重新检查上面两行。插件通过 Windows `SendInput` 发送 F23 和 F24，其他全局快捷键可能产生冲突。
- **停车时 Ctrl 偶尔多退了一层？** 插件根据停车、室内区域、镜头和近期菜单操作判断是否在改车店，其他停车区域也可能触发。短按 ↑ 或主键盘 1 会开启最长 8 秒的手机返回判断。原有 Ctrl 绑定仍然有效。

插件仅在游戏位于前台且玩家坐在已识别车型的驾驶位时启用。步行、乘客、飞机、直升机和未知车型均跳过。[车型筛选规则](tools/models.py) 启用了 270 个车型 ID。模拟测试覆盖这些 ID，游戏内效果可能随车型和镜头变化。

[编译和测试](BUILD.md) · [反馈问题](https://github.com/CHampppppppp/driver-focus/issues/new) · [MIT 许可](LICENSE) · [第三方鸣谢](NOTICE.md)

本项目由社区独立开发，与 Rockstar Games、Take-Two Interactive、LarpCity 和 ViceHook 均无官方关联。
