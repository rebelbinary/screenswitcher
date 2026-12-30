<p align="center">
  <img src="docs/images/screen-switcher.png" width="128" height="128" alt="Screen Switcher app icon">
</p>

# Screen Switcher

**Switch your monitors with the same button you use for your keyboard and mouse.**

Screen Switcher runs in the Windows system tray. When your USB switch moves the shared devices to another machine, Screen Switcher asks every matching monitor to change inputs over DDC/CI. Only the Windows machine needs the app.

For example, connect a desktop to DisplayPort and a laptop dock to HDMI 1 on both monitors. Press the USB switch once to move the keyboard, mouse and screens to the laptop. Press it again to return to the desktop.

[Get started](#get-started) · [Configure devices](#configure-devices) · [Controls](#controls) · [Troubleshooting](#troubleshooting)

<p align="center">
  <img src="docs/images/settings.png" width="486" alt="Screen Switcher Settings with DisplayPort assigned to This machine, HDMI 1 assigned to Other device, and automatic switching and wake sync enabled">
</p>

## Will it work with my setup?

| Component | What you need |
| --- | --- |
| Windows host | 64-bit Windows 10 or 11 with .NET Framework 4.8. Keep Windows awake for automatic switching. |
| USB switch | At least one shared device that disconnects from Windows when you press the switch. A KVM that emulates a permanent keyboard may still work with a pass-through USB device. |
| Monitors | DDC/CI input selection over the Windows video connection, including while the other source is displayed. Brightness control alone doesn’t prove input switching works. |
| Video connections | DisplayPort, HDMI 1 or HDMI 2. Use the same port assignments across all matching screens. |

The defaults reflect a BENFEI USB 3.0 switch, a Fosi Audio K5 Pro DAC, a DURGOD Taurus K320 keyboard and two ASUS VG27AQ monitors. You can change the device IDs for other hardware.

## Get started

1. [Download the source ZIP](https://github.com/rebelbinary/screenswitcher/archive/refs/heads/main.zip) and extract it to a writable folder, or clone the repository.
2. Run [build.cmd](build.cmd) to create **ScreenSwitcher.exe**. It uses the Windows .NET Framework C# compiler. No Visual Studio or NuGet packages are required.
3. Enable **DDC/CI** on each monitor if it has that setting. Turn on both video sources and switch USB to Windows.
4. **Using different hardware?** [Configure devices](#configure-devices) before launching. Starting the app with the wrong USB IDs can make it think the other device has control.
5. Launch **ScreenSwitcher.exe** and double-click its tray icon. Check the hidden icons menu if necessary. Choose **This machine** and **Other device**, then click **Save**.
6. Try both directions with the physical switch. Once everything works, enable **Start at Windows sign-in** and save again.

### Upgrading from an earlier version

Exit the old tray app, build in the same folder and launch **ScreenSwitcher.exe**. On first launch, Screen Switcher copies existing settings and device IDs if the new files are missing. It also updates the old sign-in entry if it points to the previous executable in that folder. If you moved the app, check **Start at Windows sign-in** and save the new path.

### Try an input safely

Use the **Preview input** buttons in Settings while the keyboard is connected to Windows. Screen Switcher reads each monitor’s current input before switching. Choose **Keep input** to stay there, or press **Esc** to go back. If you do nothing, Screen Switcher attempts to restore each previous input after 15 seconds.

<img src="docs/images/preview.png" width="416" alt="Keep this input dialog with a 15-second countdown, Restore (Esc) and Keep input buttons">

Saving a changed assignment for the active device also uses this preview when automatic switching is enabled. Keep the physical monitor controls within reach during setup. If the display stops accepting commands, software cannot switch it back.

## Configure devices

In **Device Manager**, open a shared device’s **Properties → Details → Hardware Ids**. Copy only the part that looks like `VID_0BDA&PID_4A15`. Under **Monitors**, find the model code following `MONITOR\`, such as `AUS2722`. To list display IDs without changing inputs, run `.\ScreenSwitcher.exe probe` in PowerShell and open `Switch.log`.

For first launch, create a plain text file named **ScreenSwitcher.devices** alongside the executable. Replace the three lines below with your own values.

```text
VID_0BDA&PID_4A15,VID_2F68&PID_0082
AUS2722
2
```

1. **Shared USB IDs** — one or more comma-separated IDs. Choose devices that move together. Identical vendor and product IDs count as the same device.
2. **Monitor model IDs** — comma-separated models to control. Every matching monitor receives the same input command.
3. **Expected screen count** — a number from 1 to 16 used for retries and preview checks. It doesn’t limit how many matching screens receive commands.

Later, use **Settings → Devices**. Saving here applies the new device list immediately.

<img src="docs/images/devices.png" width="476" alt="Devices dialog showing two shared USB IDs, monitor model AUS2722 and two expected screens">

## Controls

<img src="docs/images/tray.png" width="176" alt="Tray menu with Settings, Sync with USB now, three direct input shortcuts and Exit">

| Action | What happens |
| --- | --- |
| **Sync with USB now** | Rechecks the shared devices and applies the current assignment once, even with automatic switching paused. It cannot move the physical switch or wake a computer. |
| **Select DisplayPort / HDMI 1 / HDMI 2** | Changes all matching screens immediately, without a preview. The next sync can override this choice. |
| **Follow the USB switch automatically** | Checks every half second. All tracked devices present selects this machine after 1.5 seconds. All absent selects the other device after 3.5 seconds. A partial match leaves the screens alone. |
| **Sync again on wake and unlock** | Restores the correct input if the screens changed while Windows slept, even if the USB switch never moved. |
| **Only switch when USB connects to this machine** | Lets a second controller handle the other device. Each controller should only select its own input when it receives USB. Leave this off for a single Windows controller. |

### Optional input fallback

Screen Switcher can try the unused port if a monitor switches away from the **Other device** input. For example, if Windows uses DisplayPort and the other device uses HDMI 2, the fallback is HDMI 1. The option is off by default and unavailable when both assignments match or only this machine controls its own input.

After a sync to the other device, Screen Switcher waits 5–60 seconds and checks each reachable monitor once. It only tries the spare port if the original request succeeded or the input was observed, two readings show neither the requested nor the spare input, and USB is still away.

**A blank picture doesn’t necessarily change the reported input.** If the display still reports the requested port, use the tray shortcut. Screen Switcher cannot reliably detect a missing video signal.

## Troubleshooting

| Symptom | What to check |
| --- | --- |
| The displays switch unexpectedly | Unplugging every tracked USB device looks like moving the switch. Check the IDs on both sides and track a device that stays connected to the switch. |
| Only one direction works | Try a direct video cable. Some monitors, docks, adapters and KVMs drop the DDC/CI connection when the input changes. |
| A monitor is missing | Run `.\ScreenSwitcher.exe probe` and check `Switch.log`. Compare the model ID with the Devices list. Mirrored displays sharing one Windows monitor handle are skipped. |
| The wrong input appears | The app uses MCCS input source `0x60` with decimal values 15 for DisplayPort, 17 for HDMI 1 and 18 for HDMI 2. Verify that your monitor uses these values. |
| The build fails because the executable is locked | Choose **Exit** from the tray menu before rebuilding. |

<details>
<summary>Command line, local files and removal</summary>

Run these commands from the app folder in PowerShell.

| Command | Effect |
| --- | --- |
| `.\ScreenSwitcher.exe probe` | Logs USB ownership, display IDs and current inputs without switching. |
| `.\ScreenSwitcher.exe this` | Requests the input assigned to this machine once. Legacy alias `pc`. |
| `.\ScreenSwitcher.exe other` | Requests the other device’s input once. Legacy alias `mac`. |
| `.\ScreenSwitcher.exe test` | With the first matching screen on DisplayPort, tries HDMI 1 for six seconds and attempts to return. Exit the tray app first. [Test-One-Screen.cmd](Test-One-Screen.cmd) runs this same fixed-port test. |

Preferences, hardware IDs and diagnostics stay beside the executable in `ScreenSwitcher.ini`, `ScreenSwitcher.devices` and `Switch.log`. To remove the app, uncheck **Start at Windows sign-in**, save, exit from the tray and delete the folder.

</details>

Built with C# and Windows Forms. [Switch.cs](Switch.cs) uses the [Windows physical monitor API](https://learn.microsoft.com/en-us/windows/win32/api/lowlevelmonitorconfigurationapi/nf-lowlevelmonitorconfigurationapi-setvcpfeature) to send input commands.
