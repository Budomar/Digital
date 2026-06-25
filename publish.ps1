<#
.SYNOPSIS
    Собирает самодостаточный (self-contained) билд приложения Digital.
.DESCRIPTION
    Выполняет dotnet publish с флагом --self-contained для Windows x64.
    Результат кладётся в папку publish\ — оттуда можно копировать на другие ПК.
.EXAMPLE
    .\publish.ps1
    .\publish.ps1 -Configuration Release
    .\publish.ps1 -Configuration Release -TargetFramework net10.0-windows
#>

param(
    [string]$Configuration = "Release",
    [string]$RuntimeIdentifier = "win-x64",
    [string]$TargetFramework = "net10.0-windows",
    [string]$OutputPath = "publish",
    [switch]$Open
)

# Определяем корень проекта
$ProjectRoot = $PSScriptRoot
$ProjectFile = Join-Path $ProjectRoot "src\Digital\Digital.csproj"
$PublishDir = Join-Path $ProjectRoot $OutputPath

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Digital - Self-Contained Publish" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Проверяем наличие .NET SDK
Write-Host "[1/5] Проверка .NET SDK..." -ForegroundColor Yellow
$dotnetVersion = dotnet --version
if (-not $dotnetVersion) {
    Write-Host "[ОШИБКА] dotnet не найден. Установите .NET 10 SDK." -ForegroundColor Red
    Write-Host "Ссылка: https://dotnet.microsoft.com/download/dotnet/10.0" -ForegroundColor Gray
    exit 1
}
Write-Host "  .NET SDK: $dotnetVersion" -ForegroundColor Green

# Проверяем наличие проекта
if (-not (Test-Path $ProjectFile)) {
    Write-Host "[ОШИБКА] Проект не найден: $ProjectFile" -ForegroundColor Red
    exit 1
}
Write-Host "  Проект найден: $ProjectFile" -ForegroundColor Green

# Очищаем папку публикации
Write-Host ""
Write-Host "[2/5] Очистка папки публикации..." -ForegroundColor Yellow
if (Test-Path $PublishDir) {
    Remove-Item $PublishDir -Recurse -Force
    Write-Host "  Старая папка удалена." -ForegroundColor Green
} else {
    New-Item -ItemType Directory -Path $PublishDir -Force | Out-Null
    Write-Host "  Папка создана." -ForegroundColor Green
}

# Запускаем publish
Write-Host ""
Write-Host "[3/5] Сборка (Configuration: $Configuration, RID: $RuntimeIdentifier)..." -ForegroundColor Yellow
Write-Host "  Команда: dotnet publish $ProjectFile -c $Configuration -r $RuntimeIdentifier --self-contained true -f $TargetFramework -o $PublishDir" -ForegroundColor Gray

$publishResult = dotnet publish $ProjectFile -c $Configuration -r $RuntimeIdentifier --self-contained true -f $TargetFramework -o $PublishDir 2>&1
$publishExitCode = $LASTEXITCODE

if ($publishExitCode -ne 0) {
    Write-Host ""
    Write-Host "[ОШИБКА] Сборка не удалась. Вывод:" -ForegroundColor Red
    $publishResult | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}

# Проверяем, что exe существует
Write-Host ""
Write-Host "[4/5] Проверка результата..." -ForegroundColor Yellow
$exePath = Join-Path $PublishDir "Digital.exe"
if (-not (Test-Path $exePath)) {
    Write-Host "[ОШИБКА] Digital.exe не найден в $PublishDir" -ForegroundColor Red
    exit 1
}

# Считаем файлы и размер
$fileCount = (Get-ChildItem $PublishDir -Recurse -File).Count
$totalSizeMB = [math]::Round((Get-ChildItem $PublishDir -Recurse | Measure-Object -Property Length -Sum).Sum / 1MB, 2)

Write-Host "  ✓ Digital.exe — найден" -ForegroundColor Green
Write-Host "  Файлов: $fileCount" -ForegroundColor Green
Write-Host "  Размер: $totalSizeMB МБ" -ForegroundColor Green

# Копируем базу данных если есть
$dbPath = Join-Path $ProjectRoot "database.db"
if (Test-Path $dbPath) {
    $destDb = Join-Path $PublishDir "database.db"
    Copy-Item $dbPath $destDb -Force
    Write-Host "  ✓ database.db — скопирован" -ForegroundColor Green
}

# Копируем SQLite DLL если лежит рядом (иногда нужно)
$sqliteDll = Join-Path $PublishDir "e_sqlite3.dll"
if (Test-Path $sqliteDll) {
    Write-Host "  ✓ e_sqlite3.dll — включена в билд" -ForegroundColor Green
}

# Итог
Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  ГОТОВО!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Папка: $PublishDir" -ForegroundColor White
Write-Host "Файл:  $exePath" -ForegroundColor White
Write-Host ""
Write-Host "Для переноса на другой ПК:" -ForegroundColor Yellow
Write-Host "  1. Скопируйте всю папку $OutputPath\" -ForegroundColor White
Write-Host "  2. Положите database.db рядом с Digital.exe" -ForegroundColor White
Write-Host "  3. Запустите Digital.exe" -ForegroundColor White
Write-Host ""

if ($Open) {
    explorer $PublishDir
    Write-Host "Папка открыта в проводнике." -ForegroundColor Gray
}