# Contributing to Voxalith

Voxalith is an independent voxel sandbox written in C# for Windows x64. See the [README](README.md) for .NET 10 setup and [Releases](https://github.com/nuiladnolol-art/Voxalith/releases) for published builds.

## Report a bug

Open a GitHub issue with the game version, your Windows version, the shortest steps to reproduce, and what you expected versus what happened. For world generation or save issues, include the seed or a minimal example if you can share it. Remove personal information from logs before posting.

## Propose a change

Keep the pull request focused, link an issue if one exists, and describe the behavior you changed and how you tested it. Add a screenshot or short recording for visual changes. For gameplay changes, consider saves and multiplayer as well as a fresh single-player world.

### Local checks

```powershell
dotnet build Voxalith.sln -c Release
dotnet run --project tools/SelfCheck/SelfCheck.csproj -c Release
dotnet run --project src/Voxalith.Game/Voxalith.Game.csproj -c Release -- --smoke
```

If a check cannot run in your environment, note it in the pull request.

## Third-party assets

For new music, sound effects, fonts, textures, or other external assets, include the original source, creator, exact license, any required attribution, and confirmation that the terms allow redistribution in both the repository and game builds. Do not submit material whose redistribution terms you cannot verify.
