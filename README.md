# Voxalith (Воксалит)

Независимая авторская воксельная игра с гладкой воксельной эстетикой (Flat / Smooth Voxel), собственным лором и процедурной генерацией.

[Атлас и метки (M)](docs/trailhead.md) · [Болота и совместимость миров](docs/wetlands.md) · [Существа и урожай](docs/fieldcraft.md) · [Версии для Windows](https://github.com/nuiladnolol-art/Voxalith/releases)

## Требования
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Windows x64)

## Сборка и запуск

```powershell
# Сборка всего решения
dotnet build Voxalith.sln -c Release

# Запуск игры напрямую
dotnet run --project src/Voxalith.Game/Voxalith.Game.csproj -c Release

# Запуск лаунчера
dotnet run --project src/Voxalith.Launcher/Voxalith.Launcher.csproj -c Release
```

## Тесты

```powershell
# Юнит-проверки ядра (Voxalith.Core)
dotnet run --project tools/SelfCheck/SelfCheck.csproj -c Release

# Headless smoke-тест игровой симуляции, физики, сейвов и мультиплеера
dotnet run --project src/Voxalith.Game/Voxalith.Game.csproj -c Release -- --smoke
```

## Сборка релиза и инсталлятора

```powershell
./build-release.ps1 -Version v1.2.0-alpha
./build-installer.ps1 -Version v1.2.0-alpha
```
В комплекте три фоновые темы, пластинка Solar Arcade и 32 эффекта из записей CC0. Источники и параметры нарезки: [реестр звуков](assets/sounds/SOURCES.tsv). [Каталог Blender, экспорт моделей, текстур и музыки](tools/Art/README.md).

## Участие и лицензия

Сообщить об ошибке или предложить правку: [CONTRIBUTING.md](CONTRIBUTING.md).
Оригинальный исходный код и скрипты сборки и тестирования доступны на условиях [MIT](LICENSE).
Музыка, звуки, шрифты, изображения и остальные игровые материалы не входят в эту лицензию; см. [условия и сведения об ассетах](assets/THIRD_PARTY_NOTICES.md).

## English summary

Voxalith is an independent C# voxel sandbox with procedural world generation. Download Windows x64 builds from [GitHub Releases](https://github.com/nuiladnolol-art/Voxalith/releases), or build with the .NET 10 SDK using the commands above. See the [contribution guide](CONTRIBUTING.md) for bug reports and local checks. [MIT](LICENSE) covers the original code only; [asset terms](assets/THIRD_PARTY_NOTICES.md) are separate.
