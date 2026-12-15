# Як викласти Katana Control на GitHub

## 1. Підготуйте окрему папку

Розпакуйте пакет у нову папку, наприклад Documents/Katana-Control, поза іншими репозиторіями. Відкрийте PowerShell саме там, де лежать README.md, .github, src, tools і docs. Робочий каталог ноутбука, весь outputs та старий Source.zip залиште на ПК.

1. Перегляньте [перелік компонентів](../THIRD_PARTY.md), авторство коду, іконки та шрифтів. Перевірте, що маєте право поширювати кожен файл. Позначте проєкт як незалежний. Не додавайте інсталятори, DLL MSI, дампи чи чужі ключі.
2. Оберіть умови використання власного коду. Щоб дозволити іншим адаптацію та поширення, додайте повний текст відповідної ліцензії у LICENSE з коректним автором та роком. Наприклад, розгляньте MIT, якщо її умови підходять. Оновіть README та правила внесків. Відкритий доступ сам по собі не надає загального дозволу на переробку. [Про ліцензії на GitHub](https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/customizing-your-repository/licensing-a-repository).
3. Виконайте [збірку](BUILD.md). Перевірте вихідний код, особливо запуск із правами адміністратора, аварійне відновлення та обмеження моделі. Окремо перевірте залежності, бо у проєкті NuGetAudit вимкнено.

~~~powershell
Get-ChildItem -Force
./tools/Test-Source.ps1
dotnet list src/Katana.csproj package --vulnerable --include-transitive
~~~

## 2. Завантажте спочатку приватно

Встановіть Git for Windows. На GitHub відкрийте **New repository**, назвіть його Katana-Control, виберіть Private. Залиште автоматичне створення README, .gitignore та ліцензії вимкненим. Створіть порожній репозиторій. У командах замініть YOUR_LOGIN, назву автора та адресу з GitHub → Settings → Emails. Для конфіденційності використайте свою адресу noreply. [Інструкція GitHub для локального проєкту](https://docs.github.com/en/migrations/importing-source-code/using-the-command-line-to-import-source-code/adding-locally-hosted-code-to-github).

~~~powershell
git --version
git init -b main
git rev-parse --show-toplevel
git config user.name "YOUR_LOGIN"
git config user.email "YOUR_NOREPLY_ADDRESS"
git add -- global.json .github .gitignore .gitattributes README.md Recovery.md CONTRIBUTING.md SECURITY.md THIRD_PARTY.md docs licenses tools src
if (Test-Path LICENSE) { git add -- LICENSE }
git status --short
git diff --cached --stat
git ls-files
git diff --cached
~~~

Зупиніться, якщо шлях за межами нової папки. У списку мають бути src/packages.lock.json, src/Fonts/OFL.txt, обидва TTF, іконка, шаблони та .github/workflows/check.yml. Перевірте всі файли вручну. Для випадково доданого файлу до першого коміту виконайте **git rm --cached -- "шлях"** і додайте правило у .gitignore. Після редагування повторіть git add для змінених файлів. Для виходу з перегляду diff натисніть q.

~~~powershell
git commit -m "Initial Katana Control 6.9.8 source and adaptation guide"
git remote add origin https://github.com/YOUR_LOGIN/Katana-Control.git
git remote -v
git push -u origin main
~~~

Увійдіть через Git Credential Manager у браузері. Не вписуйте токени в URL. Якщо origin уже існує або Git повідомляє про іншу історію, перевірте адресу й вміст репозиторію. Уникайте примусового push.

**Через браузер без Git.** На сторінці порожнього репозиторію виберіть uploading an existing file. З окремої чистої розпаковки перетягніть вміст кореня разом із прихованими файлами. Архів та результати збірки залиште локально. Перевірте вкладені каталоги й .github. Якщо браузер загубив службові файли, скористайтеся способом вище до коміту. [Обмеження розміру файлів](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github).

## 3. Перевірте перед відкриттям

- В Actions перевірте збірку Windows. Клонуйте приватний репозиторій у порожню папку й повторіть інструкцію BUILD.md. Перевірте посилання, шаблони Issues та створення звіту.
- У Settings увімкніть Issues, за можливості приватні повідомлення про вразливості та правило перевірки PR для main. Не запускайте сторонні PR на власному ноутбуці з підвищеними правами.
- Перегляньте історію всіх комітів. Якщо потрапив секрет, відкличте його й очистіть історію перед публікацією. Видалення в наступному коміті залишає стару копію.
- Запишіть у README перевірені конфігурації, ліцензію та обмеження. Коли все готово, відкрийте Settings → General → Danger Zone → Change visibility → Public. Перевірте сторінку без входу.

## 4. Випустіть версію за потреби

Публікації коду достатньо для роботи розробників. Для готової збірки використайте новий чистий клон перевіреного коміту. Звірте версію в Katana.csproj, інтерфейсі та документації. Для наступного випуску замініть 6.9.8 на нову версію. Підготуйте всі повідомлення про ліцензії залежностей і середовища .NET. Команди розраховані на один каталог check-* у свіжому клоні.

~~~powershell
git status --short
git rev-parse HEAD
./tools/Test-Source.ps1
$builds = @(Get-ChildItem artifacts -Directory -Filter 'check-*')
if ($builds.Count -ne 1) { throw 'Expected one clean build' }
$dir = $builds[0].FullName
Copy-Item docs,THIRD_PARTY.md,SECURITY.md,CONTRIBUTING.md -Destination $dir -Recurse
if (Test-Path LICENSE) { Copy-Item LICENSE -Destination $dir }
Get-ChildItem $dir -Recurse -Force
~~~

Додайте необхідні сторонні повідомлення у licenses збірки. Перевірте права на розповсюдження, антивірусом перевірте файли, розпакуйте архів окремо та перевірте Katana.exe --tests. Для реальної перевірки використовуйте тільки підтверджену конфігурацію.

~~~powershell
$zip = 'Katana-Control-6.9.8-win-x64.zip'
Compress-Archive -Path "$dir/*" -DestinationPath $zip
Get-FileHash $zip -Algorithm SHA256
~~~

Коли коміт і пакет перевірені, створіть тег лише один раз.

~~~powershell
git tag -a v6.9.8 -m "Katana Control 6.9.8"
git push origin v6.9.8
~~~

У Releases → Draft a new release виберіть тег, додайте ZIP, SHA-256, перелік змін, відомі обмеження та посилання на Recovery.md. Позначте експериментальну збірку як pre-release. Прямо зазначте відсутність компонентів MSI та які дії реально протестовано саме в цьому пакеті. Не обіцяйте сумісність усієї серії.

