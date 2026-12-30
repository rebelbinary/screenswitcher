# DeskSwitch

A Windows tray app that switches monitor inputs when you move a USB switch between two devices. Only the Windows PC runs the app. The other device can be any video source. Windows infers ownership from USB presence.

## Quick start

1. On 64-bit Windows 10 or 11 with .NET Framework 4.8, clone or download this repository into a writable folder. Run **build.cmd** to create **DeskSwitch.exe**. No separate SDK is needed. Exit any older copy before rebuilding or launching.
2. Enable **DDC/CI** in each monitor's settings if the option exists. Connect both computers and put the USB switch on the Windows side.
3. The defaults target the setup below. **For different hardware, configure the IDs before first launch** using the instructions below.
4. Run **DeskSwitch.exe**. Look in the tray overflow if the icon is hidden. Double-click it for **Settings**. Choose the input for **This machine** and **Other device** and click **Save**. With automatic switching enabled, saving triggers a sync.
5. Test switching in both directions with both devices awake. Keep the monitor controls accessible in case you need to select the PC input manually. Once everything works, enable **Start at Windows sign-in**. Keep the executable in the same folder.

## Default setup

| Component | Default |
| --- | --- |
| USB switch | BENFEI USB 3.0, two devices |
| Shared devices | Fosi Audio K5 Pro and DURGOD Taurus K320 |
| Displays | Two ASUS VG27AQ, Windows model ID AUS2722 |
| This machine | DisplayPort on both monitors |
| Other device | HDMI 1 on both monitors |

## Other switches and displays

The switch brand does not matter if switching **removes the tracked devices from Windows** and reconnects them when you switch back. A KVM that emulates a permanently connected keyboard may still work if you track a pass-through device such as a DAC. USB devices with the same vendor and product IDs are indistinguishable.

Use Device Manager → device Properties → Details → Hardware Ids. For USB devices copy just the VID and PID portion. For displays look under Monitors and take the model after MONITOR\. To see display IDs without changing inputs, run **DeskSwitch.exe probe** from a terminal and open **Switch.log**.

Before first launch on different hardware, create **DeskSwitch.devices** beside the executable as a plain text file with three lines. The example below contains the defaults. Replace them with your own values.

```text
VID_0BDA&PID_4A15,VID_2F68&PID_0082
AUS2722
2
```

1. One or more USB IDs, comma-separated. Pick devices that move with the switch.
2. Allowed monitor model IDs, comma-separated. Every matching display receives the same input selection, including identical models.
3. Expected number of screens (1–16). This controls retries, not which screens are selected.

You can change these later under **Settings → Devices**. Saving devices applies them immediately. The remaining preferences live in **DeskSwitch.ini**. Settings and logs stay local.

## Controls

- **Preview input** in Settings saves each monitor’s current input before switching. Press **Esc** to restore the previous inputs or choose **Keep input** to stay on the new source. Without confirmation the app attempts to restore after 15 seconds. The same preview applies when saving a changed assignment for the active device with automatic switching enabled. Keep the keyboard connected to Windows to use Esc. If a monitor stops accepting DDC/CI commands, use its physical controls. Tray shortcuts still switch directly.

- **Sync with USB now** reads the devices again, waits for them to settle, then applies the assigned input once, even with automatic switching paused. It cannot move the physical USB switch or wake a sleeping computer.
- **Select DisplayPort / HDMI 1 / HDMI 2** sends a manual command to all matching monitors. The next automatic sync can override it. Disable automatic switching for a persistent override.
- **Follow the USB switch automatically** checks every half second. All tracked devices present means this machine (1.5 second delay). All absent means the other device (3.5 second delay). A partial match leaves the inputs alone. Unplugging all tracked devices also looks like switching to the other device.
- **Sync again on wake and unlock** rechecks USB ownership even if it never changed. For example, if the screens moved to the other device during PC sleep but USB stayed on the PC, waking Windows requests DisplayPort again. No switching commands run while Windows sleeps.
- **Input fallback** is off by default. The checkbox follows **Other device** and offers the port assigned to neither device. For example, with this machine on DisplayPort and the other device on HDMI 2, the fallback is HDMI 1. It is disabled if both assignments match or local-only mode is on. After a sync to the other device, DeskSwitch waits 5–60 seconds and checks each reachable monitor once. It tries the spare port only if the primary input was observed or the request succeeded, two readings show neither the primary nor the spare input, and USB is still away. A blank screen that still reports the primary input needs a manual tray shortcut.

## Compatibility and troubleshooting

- The display and graphics connection must support DDC/CI input selection (MCCS VCP 0x60). The app assumes DisplayPort 1 = 15, HDMI 1 = 17 and HDMI 2 = 18. Brightness control alone does not establish compatibility. Other model IDs and input codes have not been verified on the default setup.
- The PC needs to retain access to the monitor while the other computer is displayed. Some docks, adapters, KVMs and monitors block commands or disconnect the inactive input. Try a direct cable. A monitor that disappears from Windows entirely cannot be controlled until it reconnects. Mirrored configurations with multiple physical displays per Windows monitor handle are skipped.
- There is no reliable video signal detector here. The tested displays reported input selection but did not provide frequency readings in the probe. The app does not continuously scan ports or provide different assignments per monitor.
- Run **DeskSwitch.exe probe** to record detected displays and input values in **Switch.log**. The same file records command errors. A sent command is not proof of a visible picture. If USB ownership is unexpected, check the IDs with the switch on each side. Check the log for access errors if Windows blocks settings or control.
- **Test-One-Screen.cmd** is optional. Exit the tray app first. With the first matching monitor on DisplayPort, this requests HDMI 1 for six seconds and attempts to restore DisplayPort. The test uses fixed ports regardless of preferences. Restore the input manually if necessary.
- Command line arguments **this** and **other** (legacy aliases **pc** and **mac**) request the configured input once. **probe** only reads devices. **test** runs the one-screen test.
- To remove DeskSwitch, uncheck startup, save, exit the tray app and delete the app folder.

The implementation uses the Windows [physical monitor API](https://learn.microsoft.com/en-us/windows/win32/api/lowlevelmonitorconfigurationapi/nf-lowlevelmonitorconfigurationapi-setvcpfeature).

## Using a second controller

Leave **Only switch when USB connects to this machine** off for normal operation. Enable it if the other device controls its own input. Each controller should select its own source only when it has USB. Without a second controller, you will need to select the other input manually in this mode.
