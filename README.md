# StudTrack

A simple student assignment and exam tracker with a terminal-style dark theme.

## Features

- Track assignments and exams in separate tabs
- Add, edit, and delete items
- Search by subject, filter by status (Not Assigned, New, Pending, Done)
- Date picker for deadline selection
- Status colors: red (Not Assigned), green (New), orange (Pending), gray (Done)
- Data saved to `AppData\Roaming\StudTrack\data.json`

## Requirements

- .NET 7 Runtime ([download](https://dotnet.microsoft.com/download/dotnet/7.0))

## Build from Source

```bash
git clone https://github.com/dzariefIman/StudTrackBuild.git
cd StudTrackBuild
dotnet build
```

## Publish Single-File Exe

```bash
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o publish
```

## Download

Grab the latest exe from [Releases](https://github.com/dzariefIman/StudTrackBuild/releases).

## Tech Stack

- C# / .NET 7
- Windows Forms
- JSON persistence (System.Text.Json)
