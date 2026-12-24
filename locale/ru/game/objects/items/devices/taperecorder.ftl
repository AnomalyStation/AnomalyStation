# machine draft
playing = <b>ИГРАЕТ</b>
# machine draft
m-s = <b>{ $a1 }</b>м <b>{ $a2 }</b>с
# machine draft
no-tape-inserted = <b>КАССЕТА НЕ ВСТАВЛЕНА</b>
# machine draft
the-display-reads = На дисплее написано:
# machine draft
wont-fit = не влезет!
# machine draft
inserted = вставлено { $a1 }
# machine draft
no-tape = нет ленты!
# machine draft
stop-the-tape-first = сначала остановите ленту!
# machine draft
ejected = извлечено { $a1 }
# machine draft
cant-use = нельзя использовать!
# machine draft
no-spooled-tape = нет намотанной ленты!
# machine draft
stop-recording-first = сначала остановите запись!
# machine draft
already-playing = уже играет!
# machine draft
started-recording = запись начата
# machine draft
second-left = осталось { $a1 } { $a1 ->
        [one] секунда
       *[few] секунды
        [many] секунд
    }
# machine draft
tape-full = лента заполнена!
# machine draft
stopped-recording = запись остановлена
# machine draft
stopped-playing = перестали играть
# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# BandaStation: code/game/objects/items/devices/taperecorder.dm
started-playing = начало проигрыша записи
# BandaStation: code/game/objects/items/devices/taperecorder.dm
recording-ended = запись закончена
# BandaStation: code/game/objects/items/devices/taperecorder.dm
skipping-seconds-of-silence = Пропуск { $a1 } секунд тишины.
# BandaStation: code/modules/food_and_drinks/machinery/microwave.dm
its-empty = пусто!
# machine draft
tape-is-empty = лента пуста!
# machine draft
cant-print-that-fast = нельзя печатать так быстро!
# machine draft
transcript = <b>Расшифровка:</b><br><br>
# machine draft
paper-transcript = бумага - 'Стенограмма «{ $a1 }»'
# machine draft
tape = Лента
# machine draft
data-corrupted-cant-print = данные повреждены, печать невозможна!
# machine draft
page = { $a1 } страница { $a2 }
# machine draft
transcript-printed-page = стенограмма напечатана{"\u000A"}{ $a1 } { $a1 ->
        [one] страница
       *[few] страницы
        [many] страниц
    }
# machine draft
it-looks-like-the-tape-is-unspooled = Похоже, лента размотана. Отвёртка может это исправить.
# machine draft
flipped-tape = лента перевёрнута
# machine draft
unspooled-tape = размотанная лента
# machine draft
respooling-tape = перемотка ленты...
# machine draft
respooling-failed = перемотка не удалась!
# machine draft
tape-respooled = лента перемотана
# machine draft
text = { CASE($a1, "nom") } ({ $a2 })
    .gen = { CASE($a1, "gen") } ({ $a2 })
    .dat = { CASE($a1, "dat") } ({ $a2 })
    .acc = { CASE($a1, "acc") } ({ $a2 })
    .ins = { CASE($a1, "ins") } ({ $a2 })
    .pre = { CASE($a1, "pre") } ({ $a2 })
    .gender = { GENDER($a1) }
