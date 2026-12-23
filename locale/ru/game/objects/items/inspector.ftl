# machine draft
cell-cover = { $a1 ->
        [opened] крышка батареи открыта
       *[closed] крышка батареи закрыта
    }
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
already-has-a-cell-installed = В { CASE($a1, "pre") } уже установлен элемент питания.
# machine draft
you-successfully-install-into = Вы успешно устанавливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/power/apc/apc_attack.dm
removes-from = { CAPITALIZE($a1) } вытаскивает { CASE($a2, "acc") } из { CASE($a3, "gen") }!
# machine draft
you-remove = Вы убираете { CASE($a1, "acc") }.
# machine draft
use-on-an-item-to-scan-if = Используйте на предмете, чтобы проверить, является ли он контрабандой или содержит её.
# machine draft
its-cell-cover-is-closed-it-looks = Крышка батареи закрыта. Её, похоже, можно <strong>вынуть</strong>, но для этого нужен подходящий инструмент.
# machine draft
its-cell-cover-is-open-exposing-the = Крышка батареи открыта, виден слот. Её, похоже, можно <strong>вставить</strong> на место, но для этого нужен подходящий инструмент.
# machine draft
the-slot-for-a-cell-is-empty = Слот для элемента питания пуст.
# machine draft
close-cover-first = сначала закройте крышку!
# machine draft
check-cell = проверьте батарею!
# machine draft
contraband-detected = обнаружена контрабанда!
# BandaStation: modular_bandastation/translations/public/ru_emotes.toml
clear = прочистить горло
# machine draft
is-firmly-in-place-ctrl-click-with = { CAPITALIZE(CASE($a1, "nom")) } прочно сидит на месте. Ctrl-ЛКМ пустой рукой, чтобы извлечь.
# machine draft
battery-panel = { $a1 ->
    [close] Закрыть батарейный отсек
   *[open] Открыть батарейный отсек
 }
# machine draft
install-cell = Установить батарею
# machine draft
remove-cell = Вынуть батарею
# machine draft
contraband-scan = Досмотр на контрабанду
