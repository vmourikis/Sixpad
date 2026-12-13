# Sixpad

A floating Windows shortcut guide for a six-key macro pad. Click a button to use it with the foreground app, or connect a keypad configured to send F13 through F18.

![Sixpad showing the Daily profile](Sixpad.png)

## Build and run

On Windows with the .NET Framework 4.x compiler, run `build.cmd` from the repository folder and launch `Sixpad.exe`. No package downloads are needed.

## Using Sixpad

- Drag the title to move the guide. The minus button hides it. Use the tray icon to restore it or exit.
- Choose Tap, Double tap or Hold to preview and click the corresponding action.
- Use the arrows to switch profiles. Right-click a button to edit it. Duplicate a profile to make a new layout.
- For automatic switching, add comma-separated process names without .exe to a profile and enable Auto profiles.
- Copy + AI copies the selection and opens ChatGPT. Paste and send manually.
- Settings live in profiles.json beside the executable. Keep the folder writable. Text snippets are stored in plain text, so avoid storing secrets.

## Hardware

Physical input is optional and has not been tested with the intended device. Enable F13–F18 only after configuring the keypad to send those keys in reading order. These hotkeys are global and shared across keyboards. Sixpad does not flash device firmware. Double taps have a 275 ms window and holds trigger after about 520 ms.
