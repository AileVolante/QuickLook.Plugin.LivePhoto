# QuickLook.Plugin.LivePhoto

Windows [QuickLook](https://github.com/QL-Win/QuickLook) preview plugin for ZIP-based `.livp` Live Photos. Plays the embedded clip once, then returns to the still.

## 安装和使用

1. 安装 Windows 版 QuickLook 和所需的 HEIF、HEVC 解码扩展。
2. 从 [Releases](https://github.com/AileVolante/QuickLook.Plugin.LivePhoto/releases) 下载 QuickLook.Plugin.LivePhoto.qlplugin。选中文件，按空格，在 QuickLook 中安装并重启 QuickLook。
3. 在文件资源管理器选中 LIVP，按空格预览。默认静音播放一次，结束后显示照片。
4. 单击 LIVE 重播或停止。按住画面 0.3 秒重播，松开停止。点击 Muted 开启声音。让资源管理器保留焦点即可用方向键切换文件。

## Install

Download the .qlplugin from Releases, select it in Explorer, press Space, install and restart QuickLook. Select a LIVP file and press Space. Click LIVE to replay, hold the image for a moment for press-and-hold playback, or click Muted to enable audio.

## Compatibility and privacy

- Preview build targeting QuickLook 4.6 on Windows x64. Tested in a standalone WPF host with 11 HEIC/MOV samples. Explorer integration may vary by QuickLook version.
- Intended for one still (HEIC, HEIF, JPEG or PNG) and one MOV or MP4 inside a ZIP. Not for paired loose files. Requires Windows codecs. Maximum 128 entries, 64 MiB per still and 256 MiB per clip. Preview width is 2560 pixels. Rotation correction covers typical quarter-turn clips with a matching still.
- Local only. The original is read-only. Playback uses a temporary QLLive-*.mov in the user temp folder. The plugin attempts removal on cleanup. A crash or locked file may leave a temporary copy.
- No sample photos or QuickLook binaries are distributed.

## Build

In Windows PowerShell with .NET Framework 4.8, run:

    .\build.ps1 -Common 'C:\path\to\QuickLook.Common.dll'

Use the assembly from your QuickLook installation. The .qlplugin is written to dist. This is an independent plugin.
