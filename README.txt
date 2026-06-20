# MouseHz

A minimal Windows overlay that displays the mouse polling rate in real time. It stays on top of all windows and shows only the current Hz value.

## Features
- Always on top
- Click-through overlay
- System tray icon with exit menu
- Clean GitHub-ready project structure

## Requirements
- .NET 8 SDK or .NET 7 SDK with Windows Desktop support

## Run
1. Open this folder in VS Code.
2. Run in terminal:
   ```powershell
   dotnet run --project .\MouseHzOverlay.csproj
   ```

## Publish
```powershell
dotnet publish .\MouseHzOverlay.csproj -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true
```

## GitHub
This folder includes a `.gitignore` for .NET projects, so it can be pushed to GitHub without build artifacts.

> Note: The app measures mouse movement events and shows an approximate polling rate. Some mice/drivers may report fixed values.
