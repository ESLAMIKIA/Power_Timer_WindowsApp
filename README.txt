POWER TIMER — UPDATED UI

Features:
- Dark modern desktop interface
- Quick presets: 15 minutes, 30 minutes, 1 hour, 2 hours, 4 hours, 8 hours
- Custom hours/minutes
- Shutdown or Restart
- Live countdown
- Cancel scheduled Windows action
- Self-contained single-file EXE publishing

Build:
1. Install .NET 8 SDK on Windows.
2. Open this folder in VS Code.
3. Run build.bat.
4. Find PowerTimer.exe in:
   bin\Release\net8.0-windows\win-x64\publish\

The app uses Windows shutdown.exe. The scheduled action continues if the
Power Timer window is closed. Cancel uses shutdown /a.

Save your work before scheduling shutdown/restart.
