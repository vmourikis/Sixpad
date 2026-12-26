# Sixpad

A floating Windows shortcut guide for a six-key macro pad. Click a button to use it with the foreground app, or learn six distinct keyboard keys from a connected keypad.

Sixpad v1.0.0 includes **Daily**, **Research** and **Trading** in a single portable application. Press the rotary knob to cycle through them.

![Sixpad animated showcase showing profile switching, gesture previews, opacity and scaling](Showcase.gif)

## Installation

Sixpad is a portable Windows application. It runs on Windows 10 or 11 with .NET Framework 4.x.

1. Open the [latest release](https://github.com/vmourikis/Sixpad/releases/latest) and download the `Sixpad-windows.zip` asset.
2. Extract the ZIP to a writable folder, such as a Sixpad folder in Documents.
3. Double-click `Sixpad.exe`. The shortcut guide opens in the bottom-right corner of your primary monitor.
4. Right-click the Sixpad system tray icon to adjust window size or opacity and open settings.
5. Connect a programmable keypad and follow the setup steps below. Mouse-clickable shortcuts are available immediately.

**Updating an existing installation**

Exit Sixpad from the tray, replace Sixpad.exe with the downloaded copy and restart it. Keep profiles.json beside the executable to retain your settings.

To start Sixpad when you sign in, open **Edit** and select **Start with Windows**, then save. To move the window to the bottom-right corner, select **Reset to bottom right** in the tray menu. Sixpad also opens at the bottom-right at startup.

### Build from source

1. Clone or download this repository.
2. On Windows with the .NET Framework 4.x compiler, run `build.cmd` in the repository folder.
3. Launch the resulting `Sixpad.exe`. No packages need to be downloaded.

## Using Sixpad

- Drag the title to move the guide. The minus button hides it. Use the tray icon to restore it or exit.
- Right-click the Sixpad tray icon and choose **Window opacity** to set transparency from 40% to 100%. The default is 80%. Choose **Window size** in the same menu to scale the guide between 60% and 150%. Both choices are saved.
- Choose **Color theme** from the tray menu for Mint, Ocean, Violet, Amber, Rose or Light. Use **Custom accent** to choose your own accent color. Sixpad adjusts low-contrast accents for readability.
- Each tile uses teal for **Tap**, blue for **2×** (double tap) and amber for **Hold**. Both the gesture and its action use the same color. Click a row to invoke its action, or right-click it to edit that gesture.
- Use the arrows to switch profiles. Right-click a button to edit it. Duplicate a profile to make a new layout.
- For automatic switching, add comma-separated process names without .exe to a profile and enable Auto profiles.
- **Copy + AI** copies selected text and opens ChatGPT. Paste and send manually.
- The **Daily**, **Research** and **Trading** profiles cover application launching, AI and research workflows, and equity analysis. Press the knob to switch between them.
- **AI prompt** actions copy the current selection, prepend the assigned instruction, and open ChatGPT. Paste the prepared prompt and submit it yourself. Without a selection, Sixpad prepares the instruction alone.
- **Web search** opens a Google search for selected text, or the Google homepage if no text is selected. Use it when you intend to search that text online.
- **Translate to Greek** copies the current selection and opens Google Translate with automatic source-language detection and Greek as the target. Short selections are prefilled. Longer selections remain copied for pasting into the translation tab.
- **Launch app** accepts an existing Windows executable or shortcut (`.exe` or `.lnk`). Installed Start Menu shortcuts preserve application-specific launch arguments.
- Settings live in profiles.json beside the executable. Keep the folder writable. Text snippets are stored in plain text, so avoid storing secrets.

### Daily buttons

![Sixpad Daily profile](Sixpad.png)

| Button | Tap | Double tap | Hold |
|---|---|---|---|
| 01 | ChatGPT | Print screen | Shut down |
| 02 | File Explorer | Record screen | Lock |
| 03 | VSCode | LoL | Sleep |
| 04 | Firefox | VirtualBox | Restart |
| 05 | Codex | To English | Ask Codex |
| 06 | Discord | To Greek | Screen + AI |

VSCode, Firefox, VirtualBox, League of Legends, Codex and Discord launch their locally installed Windows apps. If a launcher is unavailable, choose **Launch app** in Edit and select the correct executable or shortcut.

**Ask Codex** copies selected text and opens the installed Codex app for you to paste it. **Screen + AI** opens the Windows screen snipping selection, waits for the captured image, then opens ChatGPT. Paste the screenshot and submit it yourself.

**Record screen** opens the Windows Snipping Tool video selection (Win+Shift+R). Select a region to start recording. Hold the designated power buttons to shut down, lock, suspend or restart Windows. Save open work before shutdown or restart.

Daily 02 Tap opens File Explorer (Win+E). Sixpad automatically replaces the old default Task Manager action. If you assigned Task Manager through **Launch app**, right-click the Tap row and select **Explorer**. Sixpad also updates other unchanged Daily defaults and adds missing core profiles. Personalized mappings and app associations are preserved.

### Research profile

![Sixpad Research profile](Research.png)

| Button | Tap | Double tap | Hold |
|---|---|---|---|
| 01 | Research topic | Compare | Plan steps |
| 02 | Fact-check | Find sources | Test ideas |
| 03 | Web search | Key points | Debug code |
| 04 | Scholar | Questions | Find risks |
| 05 | Pull requests | Explain code | Tech translate |
| 06 | Codex | Code review | Draft notes |

### Trading profile

![Sixpad Trading profile](Trading.png)

For share traders and investors, Trading gives quick access to charts, research, calendars and structured research prompts.

| Button | Tap | Double tap | Hold |
|---|---|---|---|
| 01 | TradingView charts | Stock market heatmap | Bull/base/bear thesis |
| 02 | Selected stock quote | Selected stock news | Earnings review |
| 03 | Global stock screener | Selected stock financials | Valuation review |
| 04 | Earnings calendar | Economic calendar | Pre-trade risk checklist |
| 05 | Stock market news | Dividend calendar | Compare stocks |
| 06 | Calculator | SEC company filings | Trade journal |

Select a ticker such as `AAPL` or an exchange-qualified symbol such as `NASDAQ:AAPL` before using **Stock quote**, **Stock news** or **Financials**. Sixpad copies the selection and opens the corresponding TradingView page. An exchange prefix helps distinguish similarly named symbols. With no valid ticker selected, the action opens a general chart or news page. The full selection remains in your clipboard.

Market links use [TradingView](https://www.tradingview.com/screener/), [Investing.com](https://www.investing.com/earnings-calendar/) and [SEC EDGAR](https://www.sec.gov/edgar/search/). SEC filings cover companies that file with the US regulator. Hold actions prepare an AI research prompt from selected material for manual review, pasting and submission. Prices, filings and AI-generated text should be checked against their original sources before making a trading decision.

![Sixpad color themes: Mint, Ocean, Violet, Amber, Rose and Light](Themes.png)

## Connect a keypad

1. Click **Set up keypad** on the floating window or in the tray menu.
2. Plug in your keypad. The wizard selects the newly connected keyboard interface. If already plugged in, choose its ID or unplug and reconnect it. Some USB devices expose several interfaces. If no press registers, try the other matching entry.
3. Click **Start learning**. Press and release each highlighted button once, left to right across the top row, then the bottom row.
4. Review the labels and click **Save keys**. This switches off the global F13–F18 option. The saved device reconnects automatically when Windows reports the same device path. Changing USB ports may require learning again.

![Example setup using simulated key presses](Setup.png)

Sixpad uses Windows Raw Input. It matches one keyboard interface and six key codes locally in profiles.json. Other keyboards cannot trigger learned mappings. **The original keystroke still reaches the foreground app.** Prefer unused single keys such as F13 through F18. Avoid shortcuts, typed macros and keys that perform unwanted actions. If buttons send identical codes, reassign them using the device's configuration utility first. Media-only HID controls are outside this wizard's scope. The optional knob controls below use separate hotkeys.

Double taps have a 275 ms window. Holds need a sustained key-down signal for about 520 ms. Devices sending instant presses may support taps only. The G-LRA k6_n1 (36AE:246F) has been configured and used with F13–F18.

Use **Forget keypad** to remove the mapping. The optional **Enable F13–F18** setting in Edit overrides device-specific learning and uses global hotkeys from any keyboard.

## Rotary knob

For a programmable rotary encoder, assign clockwise to F19, counterclockwise to F20, and the press to F21 in the keypad configurator. In Edit, enable **Knob: brightness / profile (F19–F21)**. Press the knob to cycle profiles. Turn clockwise to raise the brightness of the monitor containing Sixpad and counterclockwise to lower it in five-percentage-point steps. Sixpad uses DDC/CI for compatible external monitors and Windows brightness control on a single compatible built-in display. Enable DDC/CI in your monitor settings if needed. Use **Reverse knob direction** if rotation is reversed. Physical keypad lighting remains available in the separate Keypad RGB editor.

## Physical keypad RGB

RGB editing currently supports the G-LRA k6_n1 (USB VID:PID `36AE:246F`).

1. Connect the keypad over USB and close its vendor configurator.
2. Right-click the Sixpad tray icon and choose **Keypad RGB**.
3. Click any of the six swatches to choose that key's color, choose **All keys** to set them together, or **Match app theme** to copy the current accent color.
4. Choose brightness from 1 to 4, then click **Apply colors**. Sixpad writes Custom mode and checks the device's readback.
5. Use **Turn off** to extinguish the LEDs. Apply colors again to enable lighting.

Lighting changes are stored on the keypad. The six button assignments and knob mapping are preserved. Other keypad models require their own verified lighting layout and protocol.

![Sixpad physical RGB editor](RGB.png)

## Tests

Run `test.cmd` to check Raw Input registration and enumeration, simulate setup, verify mapping serialization and test gestures and reconnection. It writes a sample wizard image to setup-test.png. The tests use synthetic key data and do not send keystrokes to other apps.
