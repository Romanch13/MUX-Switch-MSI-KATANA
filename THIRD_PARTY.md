# Сторонні компоненти

| Компонент | Версія або джерело | Умови |
|---|---|---|
| Microsoft.Diagnostics.Tracing.TraceEvent | 3.1.21 | [Текст пакета](licenses/TraceEvent-LICENSE.txt) |
| NAudio.Wasapi | 2.2.1 | [Ліцензія NAudio](licenses/NAudio-LICENSE.txt) |
| System.Management | 8.0.0 | [Пакет](https://www.nuget.org/packages/System.Management/8.0.0) |
| Шрифти на основі Nunito | src/Fonts/Regular.ttf, Bold.ttf | [SIL OFL](src/Fonts/OFL.txt) та копія в licenses |

Точний склад залежностей міститься в [packages.lock.json](src/packages.lock.json). Перед поширенням self-contained збірки перевірте транзитивні пакети, умови .NET та Windows Desktop Runtime, потрібні LICENSE і THIRD-PARTY-NOTICES з конкретної версії. Цей перелік не замінює повний аудит випуску.

MSI Center, Mystic Light, бібліотеки виробника та прошивки не входять у цей пакет. Назви продуктів ідентифікують обладнання. Проєкт незалежний. Умови сторонніх компонентів не визначають ліцензію на власний код Katana Control.
