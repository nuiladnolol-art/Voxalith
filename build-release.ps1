param(
    [ValidatePattern('^v\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$')]
    [string]$Version = "v1.2.0-alpha"
)

$ErrorActionPreference = "Stop"
$rootDir = $PSScriptRoot
$distDir = Join-Path $rootDir "dist"
$buildDir = Join-Path $distDir "Voxalith-$Version-win-x64"
# Версия сборки без префикса «v» — попадает в AssemblyInformationalVersion,
# иначе лаунчер/инсталлер сообщают о себе версию из csproj и вечно предлагают обновление.
$numericVersion = $Version.TrimStart('v', 'V')

Write-Host "== [Voxalith] Сборка релиза $Version ==" -ForegroundColor Cyan

if (Test-Path -LiteralPath $buildDir) {
    Remove-Item -LiteralPath $buildDir -Recurse -Force
}
New-Item -ItemType Directory -Path $buildDir -Force | Out-Null

Write-Host "1. Публикация Voxalith.Game..." -ForegroundColor Yellow
dotnet publish "$rootDir/src/Voxalith.Game/Voxalith.Game.csproj" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false /p:PublishTrimmed=false /p:Version=$numericVersion -o "$buildDir"
if ($LASTEXITCODE -ne 0) { throw "Сбой публикации игры ($LASTEXITCODE)" }

Write-Host "2. Публикация Voxalith.Launcher..." -ForegroundColor Yellow
dotnet publish "$rootDir/src/Voxalith.Launcher/Voxalith.Launcher.csproj" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false /p:PublishTrimmed=false /p:Version=$numericVersion -o "$buildDir"
if ($LASTEXITCODE -ne 0) { throw "Сбой публикации лаунчера ($LASTEXITCODE)" }

Write-Host "3. Проверка комплекта..." -ForegroundColor Yellow
# Ассеты уже отобраны MSBuild. Повторный Copy-Item из исходников вернул бы
# в архив исключённые записи. Здесь только проверка результата публикации.
foreach ($name in @("Voxalith.exe", "Voxalith.Launcher.exe", "raylib.dll", "LICENSE",
                    "assets/THIRD_PARTY_NOTICES.md", "assets/fonts/main.ttf", "assets/fonts/OFL-Monocraft.txt",
                    "assets/sounds/SOURCES.tsv", "assets/models/items.vxm", "assets/music/01_lanterns_on_the_lake.ogg",
                    "assets/music/02_glasshouse.ogg", "assets/music/03_wind_at_the_trestle.ogg", "assets/music/disc_solar_arcade.ogg")) {
    if (-not (Test-Path -LiteralPath (Join-Path $buildDir $name) -PathType Leaf)) {
        throw "Не найден обязательный файл: $name"
    }
}
$sounds = Import-Csv -LiteralPath (Join-Path $buildDir "assets/sounds/SOURCES.tsv") -Delimiter "`t" -Encoding UTF8
if ($sounds.Count -ne 32) { throw "Неполный реестр звуков: $($sounds.Count)" }
foreach ($cue in $sounds) {
    if ($cue.eventFile -notmatch '^[a-zA-Z]+\.wav$' -or
        -not (Test-Path -LiteralPath (Join-Path $buildDir "assets/sounds/$($cue.eventFile)") -PathType Leaf)) {
        throw "Не найден файл звука: $($cue.eventFile)"
    }
}
foreach ($name in @("music/bgm1.mp3", "music/bgm2.mp3", "music/bgm3.mp3", "music/disc_circus.mp3", "sounds/totem.mp3")) {
    if (Test-Path -LiteralPath (Join-Path $buildDir "assets/$name")) {
        throw "В релиз попала запись без подтверждённых прав: $name"
    }
}

Write-Host "4. Упаковка в ZIP архив..." -ForegroundColor Yellow
$zipFile = Join-Path $distDir "Voxalith-$Version-win-x64.zip"
Compress-Archive -Path "$buildDir/*" -DestinationPath $zipFile -Force

Write-Host "5. Контрольные суммы (SHA256SUMS.txt)..." -ForegroundColor Yellow
$hash = (Get-FileHash -Algorithm SHA256 -Path $zipFile).Hash.ToLowerInvariant()
$sumsFile = Join-Path $distDir "SHA256SUMS.txt"
"$hash  $(Split-Path -Leaf $zipFile)" | Out-File -FilePath $sumsFile -Encoding ascii

Write-Host "== Релиз успешно собран: $zipFile ==" -ForegroundColor Green
Write-Host "== Контрольные суммы: $sumsFile ==" -ForegroundColor Green
