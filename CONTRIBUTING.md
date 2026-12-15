# Як долучитися

1. Перевірте ліцензію та наявні Issues. Для нової моделі створіть [заявку](docs/REPORT.md). Якщо умови використання коду ще не визначені, спочатку погодьте їх з автором.
2. Зробіть Fork, замініть YOUR_LOGIN на свій обліковий запис. Виконайте базові [тести](docs/BUILD.md) до змін.
~~~powershell
git clone https://github.com/YOUR_LOGIN/Katana-Control.git
Set-Location Katana-Control
git switch -c model/board-sensors
./tools/Test-Source.ps1
~~~
3. Дотримуйтеся [посібника адаптації](docs/PORTING.md). Один PR охоплює одну функцію. Почніть з читання. Додайте тести позитивного й негативного сценаріїв та [результати](docs/COMPATIBILITY.md).
4. Перегляньте різницю. Виберіть тільки потрібні файли. Нові файли додавайте явно через git add -- шлях.
~~~powershell
./tools/Test-Source.ps1
git status --short
git add -p
git diff --cached --check
git diff --cached
git commit -m "Add read-only sensor support for tested board"
git push -u origin model/board-sensors
~~~
5. Відкрийте Compare & pull request до main оригіналу, зв’яжіть Issue, заповніть шаблон. Вкажіть, що залишилося неперевіреним. Дочекайтеся перевірки Windows і рецензії. Про ризики для безпеки повідомляйте [приватно](SECURITY.md).
