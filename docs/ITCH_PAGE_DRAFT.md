# Just One More Peel — черновик страницы itch.io

**Короткое описание · RU**

Сними ещё один лист. Посмотри, что под ним.

**Short description · EN**

Peel one more notice. See what’s underneath.

## Описание · RU

На двери во дворе объявления наклеены в несколько слоёв. Поддень кромку пластиковой картой и снимай бумагу полоска за полоской. За снятые листы платят. Купи на эти деньги шпатель у тележки, чтобы снимать лист целиком. Отпаривателем можно поднимать несколько листов за раз.

Расчисти дверь, включи свет в подвале и доберись до архива. Под верхними листами попадаются документы с подсказками. Сними обязательные объявления, чтобы завершить смену и открыть записку на дальней стене архива. По дороге можно пополнить коллекцию оттисков в дворовом шкафу.

Одиночная игра от первого лица для Windows x64. Интерфейс на русском и английском, управление мышью и клавиатурой. Смену можно прервать и продолжить из главного меню.

## Description · EN

Notices are pasted in layers on the courtyard door. Slip a plastic card under an edge and peel the paper off strip by strip. Each sheet you remove earns money. Buy a scraper at the tool cart to lift a whole sheet, or use a steamer to loosen several at once.

Clear the door, turn on the basement light and find your way to the archive. Some top sheets hide documents with clues. Clear the required notices to finish your shift and reveal the note on the far wall of the archive. Along the way, you can add prints to the collection in the courtyard cabinet.

A single-player first-person game for Windows x64. Play with mouse and keyboard in English or Russian. You can leave your shift and resume it from the main menu.

## Инструкция запуска · RU

1. Скачай Windows-версию и распакуй все файлы в одну папку.
2. Запусти `Just One More Peel.exe` из распакованной папки. Для новой игры выбери «Начать смену». Чтобы вернуться к сохранённой смене, выбери «Продолжить».

| Клавиша | Действие |
|---|---|
| WASD и мышь | Движение и обзор |
| Удерживать ЛКМ | Снимать бумагу |
| E | Взаимодействовать с дверями, выключателем, тележкой и шкафом |
| 1 | Взять карту или купленный шпатель |
| 2 | Взять отпариватель после покупки |
| 3 | Вернуться к карте после покупки шпателя |
| Колесо мыши | Переключать шпатель и отпариватель после покупки пара |
| Esc | Пауза или возврат |

Если возникла проблема, напиши в комментариях на странице игры. Укажи версию скачанного файла, где возникла проблема и какие действия помогают её повторить.

## Download instructions · EN

1. Download the Windows version and extract all the files into one folder.
2. Run `Just One More Peel.exe` from that folder. Select **Start shift** to begin or **Continue** to return to a saved shift.

| Key | Action |
|---|---|
| WASD and mouse | Move and look |
| Hold LMB | Peel paper |
| E | Interact with doors, the light switch, the tool cart and the cabinet |
| 1 | Equip the card or the purchased scraper |
| 2 | Equip the steamer after buying it |
| 3 | Switch back to the card after buying the scraper |
| Mouse wheel | Switch between the scraper and steamer after buying steam |
| Esc | Pause or go back |

If you run into a problem, leave a comment on the game page with the version you downloaded, where the problem happened, and the steps to reproduce it.

## Обложка и кадры

Три кадра `MainRoute` с игровой камеры Unity Play Mode. Двор и спуск сняты 3 декабря 2026 в изолированной смене на рабочей сцене, проверенной в M8-QA-001. Кадр архива взят из проверки M8-ART-001.

| Кадр | Игровое состояние и происхождение |
| --- | --- |
| [Двор и заклеенная дверь](itch/mainroute/01-courtyard.png) | Чистый старт. Обычный прицел подсвечивает рабочую кромку, в руке карта, за верхними листами видны соседние слои. Unity MCP, `MainCamera`. |
| [Спуск в подвал](itch/mainroute/03-passage.png) | Шесть обязательных листов сняты, шпатель куплен. За открытой дверью лестница, тёмный подвал и штатная подсказка выключателя. Unity MCP, `MainCamera`. |
| [Находка в архиве](itch/mainroute/04-archive-ledger.png) | Под снятой инструкцией открывается журнал возврата. Существующий кадр M8-ART-001 `05-ledger-en.png`. Финальная записка за пределами кадра. |

[Обложка · 630 × 500](itch/mainroute/cover.png) остаётся отдельным макетом с ревизии `91851af`. Сверить её с выбранным комплектом перед публикацией. Прежний кадр тележки сохранён в материалах JOMP-10.

## Кредиты и лицензии

Кредиты проекта сверены с реестром и используемыми материалами MainRoute, включая мебель Kenney, тележку Savva Zakharov и витрину Innerscene. Добавлен источник текстуры потёка Leaking 009, применённой в подвале. Для фото пуговиц сохранены имя Dejan Krsmanovic, указание кадрирования, источник и CC BY 2.0. Неиспользованное фото хлеба и модель tevy Tall Glass Display Case остаются кандидатами в реестре. [Кредиты](../Assets/StreamingAssets/CREDITS.txt) · [Реестр](ASSET_SOURCES.md)

## Перед публикацией

- Черновик описывает `MainRoute`. В профиле Windows Standard сейчас включена `ThreeAreaPrototype`. Сопоставить сцену, имя EXE и кадры с комплектом RL-08 перед переносом на страницу. `Just One More Peel.exe` — имя в существующем обычном Player. Владелец выбрал комментарии на странице игры как канал обратной связи. Включить их при подготовке страницы.
- В PR-06 записан ручной проход владельца `MainRoute` за 1:56,630 активного времени. Оценка времени нового игрока остаётся открытой. [Ручной замер](PLAYTEST.md#pr-06--ручной-замер-mainroute) JOMP-08 подтверждает диагностический замер 1080p на Ryzen 7 3700X / RTX 4060 Ti. Открыты минимум PR-05 и сквозной проход обычного Windows Player в JOMP-09. В тексте страницы пока нет числовых оценок времени и системных требований. [Проход](PLAYTEST.md#m8-qa-001--проверка-mainroute-перед-выпуском) · [Замеры](PERFORMANCE.md#jomp-08--mainroute-в-windows-player-30-ноября-2026)
- До обновления атрибуции оба файла уведомлений в диагностическом Player JOMP-08 совпали по SHA-256 с исходниками. В `CREDITS.txt` добавлена PRISM 90. Состав и уведомления согласованной поставки проверить в RL-08, в том числе открытое уведомление для `libonigwrap.dll`. [Источник модели](https://www.innerscene.com/tools/library/3d-parts/prism-90-glass-vitrine-ac887367) · [Реестр](ASSET_SOURCES.md)
- [Руководство itch.io по странице игры](https://itch.io/docs/creators/design) · [Критерии качества itch.io](https://itch.io/docs/creators/quality-guidelines)
