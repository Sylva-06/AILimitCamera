# AI LIMIT Camera

《无限机兵》自由相机模组，支持竖屏拍摄、隐藏界面、暂停和慢动作。

[下载最新版](https://github.com/Sylva-06/AILimitCamera/releases/latest)

## 安装

1. 安装 [MelonLoader](https://github.com/LavaGang/MelonLoader/releases)，启动游戏一次后退出。已测试版本为 Windows x64、MelonLoader 0.7.3。
2. 将压缩包中的 `Mods` 和 `UserData` 合并到 `AI-LIMIT.exe` 所在目录。更新时保留自己修改过的 INI。
3. 进入可操作场景，打开 NumLock，按 **Insert** 开启相机。再次按下可恢复游戏镜头、界面和时间。

## 默认按键

| 按键 | 功能 |
| --- | --- |
| Insert / Home | 开关相机 / 锁定镜头 |
| F5 / F6 | 人物居中复位 / 切换横竖屏 |
| 鼠标 / 方向键 | 转动镜头 |
| 小键盘 8、5、4、6 | 前、后、左、右 |
| 小键盘 7、9 | 沿世界竖直方向升降 |
| 按住小键盘 . | 加速移动 |
| 小键盘 1、3、2 | 左倾、右倾、复位 |
| 滚轮或小键盘 −、+ | 调整视野 |
| 小键盘 * | 重置视野 |
| Delete | 隐藏或显示界面 |
| 小键盘 0 / F9 | 暂停或继续 / 慢动作或正常速度 |

编辑 `UserData/AILimitCamera.ini` 可修改按键和速度。保存后约一秒生效。按键不能重复，F12 留给截图。

卸载时退出游戏，移除 `Mods/AILimitCameraCore.dll` 即可。配置可保留。

## 构建

使用 PowerShell 7.4 或更高版本及 .NET 6 x64 运行时。先让 MelonLoader 生成游戏程序集，然后在源码目录执行以下命令，将路径换成本机游戏目录。

```powershell
./build.ps1 -Game 'E:\Games\AI Limit'
```

输出位于 `build/`。
