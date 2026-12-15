# Збірка Katana Control 6.9.8

## Потрібні інструменти

Windows 11 x64, PowerShell 7, [SDK .NET 8 x64](https://dotnet.microsoft.com/download/dotnet/8.0) та доступ до NuGet для першої збірки. Встановіть SDK 8.0.416, зафіксований у global.json. Для оновлення SDK оновіть також src/packages.lock.json і повторіть тести. Середовище виконання без SDK недостатнє. Запускайте всі команди з кореня репозиторію без підвищення прав.

```powershell
dotnet --list-sdks
dotnet --version
.\tools\Test-Source.ps1
```

Сценарій очікує чистий каталог src, виконує відновлення пакетів із фіксацією залежностей, збирає застосунок у нову папку artifacts/check-… та викликає лише --tests. Після успіху друкує шлях до збірки. Тести не перевіряють реальні команди MUX, EC чи HID. Перед запуском чужої гілки перегляньте код, проєкт MSBuild та сценарії.

## Ручна збірка

Якщо виконання сценаріїв недоступне, використовуйте ці команди в PowerShell. Якщо є кілька SDK, виберіть .NET 8 перед відновленням залежностей.

```powershell
dotnet restore src/Katana.csproj -r win-x64 --locked-mode
if ($LASTEXITCODE) { throw 'Restore failed' }
$out = Join-Path 'artifacts' ('local-' + [guid]::NewGuid().ToString('N'))
dotnet publish src/Katana.csproj -c Release -r win-x64 --self-contained true --no-restore -o $out
if ($LASTEXITCODE) { throw 'Build failed' }
Copy-Item README.md,Recovery.md -Destination $out
Copy-Item licenses -Destination $out -Recurse
$exe = Join-Path $out 'Katana.exe'
& $exe --tests | Out-String
if ($LASTEXITCODE) { throw 'Tests failed' }
Get-FileHash $exe -Algorithm SHA256
```

Для 6.9.8 базовий результат — 147 рядків PASS. Після додавання тестів число може зрости. Важливі відсутність помилок і код завершення 0. Перенаправлення в конвеєр дає PowerShell змогу дочекатися завершення WinExe.

Якщо locked-mode відхиляє залежності, звірте версію SDK та RID. Для свідомого оновлення пакетів окремим комітом виконайте `dotnet restore src/Katana.csproj -r win-x64 --force-evaluate` і перегляньте зміни у src/packages.lock.json. Не ігноруйте попередження безпеки. Перед релізом окремо виконайте `dotnet list src/Katana.csproj package --vulnerable --include-transitive`. У початковому csproj автоматичний NuGetAudit вимкнено.

## Що входить у збірку

Проєкт — WinForms, C#, net8.0-windows10.0.19041.0, win-x64. Самодостатній EXE включає .NET та шрифти. Мінімальна збірка не інсталює WMI, служби або апаратні драйвери.

| Шлях відносно src або каталогу EXE | Для чого використовується |
|---|---|
| MSI/UEFIVaribleDll.dll | Друга перевірка UEFI, оригінальне написання імені збережено |
| MSI/msiapcfg.dll | Перевірка відповідності опису інтерфейсу MSI |
| Mystic Light/UC_Mystic Light.dll | Виявлення чотиризонної клавіатури |
| Mystic Light/MsiHid_x64.dll | Виявлення HID через модуль MSI |

Ці файли відсутні навмисно. Для локальних експериментів використовуйте лише законно отримані компоненти виробника. Перевірте цифровий підпис і SHA-256 проти Msi.cs та Mystic.cs. Саме копіювання файлів не гарантує підтримки. Не підміняйте контрольні суми, не реєструйте чужі класи та не завантажуйте DLL з випадкових сайтів.

**Важливо для релізу.** csproj автоматично копіює DLL з обох каталогів до результату публікації. Навіть якщо Git їх ігнорує, вони можуть потрапити до пакета релізу. Збирайте реліз із чистого клонування.

## Режими

| Команда | Призначення |
|---|---|
| `& $exe --tests \| Out-String` | Програмні перевірки, без тестування запису на ноутбуці |
| `& $exe --diagnose \| Out-String` | Розширена діагностика конкретної машини. Не публікуйте вивід без перегляду |
| `& $exe --report \| Out-String` | ReadOnly.json поруч з EXE. За наявності файла повторне створення не спрацює |
| `& $exe --tray-test \| Out-String` | Перевірка значка у власному інтерактивному сеансі Windows |

Для заявки про невідому модель використовуйте Get-KatanaReport.ps1, а не апаратні CLI-тести. Зокрема, --rpm-test звертається до MSI, а --ram-test змінює робочий набір тестового процесу. Звичайний запуск має запит UAC та може активувати раніше збережені Fn-налаштування.
