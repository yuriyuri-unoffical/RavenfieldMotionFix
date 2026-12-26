# Ravenfield Motion Fix

[下载 1.1.0 压缩包 · Download for Windows](https://github.com/yuriyuri-unoffical/RavenfieldMotionFix/raw/refs/heads/main/dist/RavenfieldMotionFix-v1.1.0.zip)　|　[测试与复核](docs/TESTING.md)　|　[GPL-3.0-only](LICENSE)

给缺少刚体插值的载具补上平滑显示，减少 AI 步兵重新寻路时突然往回走一步的情况。适用于 Windows 版 Ravenfield 和 BepInEx 5。

![BO 105 载具抖动与 AI 步兵回退实录，左关右开](https://raw.githubusercontent.com/yuriyuri-unoffical/RavenfieldMotionFix/main/docs/comparison.gif)

左侧关闭，右侧开启。每一组都拍摄了同一局内的同一对象，使用相邻时段。24 帧采集，半速播放。折线随画面显示每帧位移。步兵的负数表示回退。[查看每帧数据](docs/comparison.csv)

## 安装和升级

1. 退出游戏，确认游戏目录已有 BepInEx 5。运行过一次游戏后，应能找到 `BepInEx/core/BepInEx.dll` 和 `BepInEx/core/0Harmony.dll`。
2. 下载本页顶部的版本压缩包并解压。若装了 1.0.0，先把旧版 DLL 移到插件目录外备份。
3. 把包中的 `BepInEx` 文件夹合并到游戏目录，最终只保留一份 `BepInEx/plugins/RavenfieldMotionFix/RavenfieldMotionFix.dll`。工坊订阅和游戏内的 Mods 菜单都无法代替这一步。
4. 启动一次游戏，检查 `BepInEx/LogOutput.log` 是否出现 `Loading [Ravenfield Motion Fix 1.1.0]`。前几次处理载具时，日志中会出现 `Interpolate` 和载具名。
5. 卸载时退出游戏，移走上述插件文件夹。独立录像客户端使用各自的 BepInEx 插件目录。

也可在解压后的目录里运行安装脚本。将示例路径换成你实际的 BepInEx 根目录。脚本遇到不同版本会停下，保留旧文件。

```powershell
.\Install.ps1 -BepInExRoot 'D:\Games\Ravenfield\BepInEx'
```

## 1.1.0 改了什么

- **载具**　移除 1.0 的两款载具白名单。插件每 0.25 秒检查游戏登记的载具，处理仍在场、存活、具有动态刚体且插值为 `None` 的移动载具。原版和模组载具共用这条规则，重生和中途生成的载具也能识别。
- **兼容性**　保留已有的 `Interpolate` 和 `Extrapolate`。跳过固定炮塔和运动学刚体。发现脚本改动已接管的插值模式后，插件会让出控制。关闭插件时只恢复自己仍控制的设置。
- **步兵**　保留地面 AI 寻路修复。新路径起点很近、AI 已经经过起点且前方短距离无阻挡时，沿用游戏自身的路点切换流程，更新本次移动方向。此功能会影响实际走位。驾驶、乘坐、游泳、爬梯和脚本路线等情形沿用原处理。

Unity 插值会让显示位置滞后约一个物理步，本次测试约为 16.7 毫秒。游戏的全局帧率、物理步长、时间倍率均保持原值。自带平滑逻辑、直接写入位置或使用独立物理系统的模组可以按名称排除。插件不会重排已录制的视频帧。

## 配置

首次运行后，退出游戏并编辑 `BepInEx/config/local.ravenfield.motionfix.cfg`，保存后重启。

| 选项 | 默认值 | 作用 |
| --- | --- | --- |
| `Enabled` | true | 总开关 |
| `Vehicles` | true | 载具显示插值 |
| `Infantry` | true | 步兵寻路修正，与其他寻路插件冲突时可单独关闭 |
| `SpectatorOnly` | false | 设为 true 后仅在旁观时启用两项修复 |
| `ExcludeVehicles` | 空 | 用英文逗号分隔的完整载具名，忽略大小写 |

例如要跳过两种载具，可在 `[Main]` 下填写 `ExcludeVehicles = BTR-152 (APC), BO 105`。优先使用插件日志中的名字。不同模组使用相同名称时会一起排除。

## 实测

日耳曼尼亚，56 对 56，24 帧采样。下表的载具偏差指每帧位移折算的时间与帧间隔之差的绝对值中位数。值越小，移动越均匀。

| 对象 | 关闭 | 开启 |
| --- | ---: | ---: |
| BO 105 | 8.340 ms | 0.086 ms |
| Schützenpanzer Typ 12-3 | 8.299 ms | 0.151 ms |
| BTR-152 (APC) | 8.331 ms | 0.042 ms |
| 步兵急折返占比 | 2.526% | 0.193% |

[分组统计](results.csv) · [筛选方法、测试边界和兼容性结果](docs/TESTING.md)

## English

Ravenfield Motion Fix is a BepInEx 5 plugin. It enables interpolation for registered mobile vehicles with a dynamic Rigidbody set to None. It also corrects stale first waypoints for walking AI. Each feature can be disabled independently. Custom vehicle controllers may need an exclusion. Interpolation adds about one physics step of visual latency.

Exit the game. Back up any older copy outside the plugins directory. Extract the [versioned ZIP](https://github.com/yuriyuri-unoffical/RavenfieldMotionFix/raw/refs/heads/main/dist/RavenfieldMotionFix-v1.1.0.zip) into the Ravenfield folder that already contains BepInEx 5. Check the log for version 1.1.0. To uninstall, remove the RavenfieldMotionFix folder from BepInEx/plugins.

The GIF shows consecutive intervals of the same helicopter and the same soldier in their respective matches. The footage plays at half speed. Lines show displacement in centimetres per captured frame. Negative infantry values indicate backward travel along the initial direction of the run.

## 从源码构建 · Build

Windows PowerShell 和 .NET Framework 4.x。将 `-Game` 指向已安装 BepInEx 5 的本机游戏目录。脚本引用本机程序集，无需联网，输出到项目中的 `BepInEx/plugins/RavenfieldMotionFix`。

```powershell
.\Build.ps1 -Game 'D:\Games\Ravenfield'
```

## 许可与致谢 · License and credits

Copyright © 2026 yuriyuri-unoffical. Plugin and scripts licensed under [GNU GPL version 3 only](LICENSE), without warranty. When distributing modified builds, provide the corresponding source under GPLv3. The license covers our code. Game footage and third-party assets remain subject to their respective owners’ rights.

感谢 SteelRaven7、BepInEx、Harmony 和 [BO 105](https://steamcommunity.com/sharedfiles/filedetails/?id=2892965461)、[Schützenpanzer Typ 12-3](https://steamcommunity.com/sharedfiles/filedetails/?id=3756858454)、[BTR-152](https://steamcommunity.com/sharedfiles/filedetails/?id=2961666224) 的作者。压缩包不含游戏文件、工坊模型、BepInEx 或 Harmony。
