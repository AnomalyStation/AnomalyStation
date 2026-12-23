# machine draft
your-suddenly-malfunctions = Ваша { CASE($a1, "nom") } вдруг даёт сбой!
# machine draft
as-your-suddenly-malfunctions-it-causes = Ваша { CASE($a1, "nom") } внезапно даёт сбой, и вы падаете на землю!
# machine draft
your-s-logic-boards-temporarily-become-u = Логические платы { CASE($a1, "gen") } временно перестают отвечать!
# machine draft
a-cell-is-already-present-in = В { CASE($a1, "pre") } уже есть элемент питания!
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-insert-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
is-already-wired-up = { CAPITALIZE(CASE($a1, "nom")) } уже подключён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-need-one-length-of-coil-to = Для подключения нужен один моток провода!
# machine draft
you-wire-the-cell-inside-of = Вы подключаете провод к элементу внутри { CASE($a1, "gen") }.
# machine draft
you-cut-the-wires-out-of = Вы вырезаете провода из { CASE($a1, "gen") }.
# machine draft
theres-no-power-cell-installed-in = В { CASE($a1, "pre") } не установлена батарея!
# machine draft
remove-from = Убрать { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
it-has-a-inserted = Вставлено: { $a1 }.{"\u000A"}{"\u000A"}{"\u0009"}{"\u0009"}{ $a2 }
# machine draft
you-can-use-a-screwdriver-to-remove = Вы можете снять { CASE($a1, "acc") } с помощью <b>отвёртки</b>.
# machine draft
it-has-an-empty-port-for-a = У него есть пустой порт для <b>элемента питания</b>.
# machine draft
its-all-wired-up = Всё подключено{ $a1 }.{"\u000A"}
# machine draft
and-ready-for-usage = {" "}и готово к использованию
# machine draft
you-can-use-wirecutters-to-remove-the = Вы можете удалить проводку с помощью <b>кусачек</b>.
# machine draft
it-has-a-couple-spots-that-still = Есть пара мест, которые всё ещё нужно <b>подключить</b>.
# machine draft
your-hurts = { CAPITALIZE(CASE($a1, "nom")) } болит...
# machine draft
it-has-two-empty-eye-sockets-for = В нём две пустые глазницы для <b>вспышек</b>.
# machine draft
one-of-its-eye-sockets-is-currently = Одна из его глазниц сейчас занята вспышкой.{"\u000A"}{"\u000A"}{"\u0009"}{"\u0009"}{"\u0009"}{ $a1 }
# machine draft
it-has-an-empty-eye-socket-for = В нём есть пустая глазница для ещё одной <b>вспышки</b>.
# machine draft
it-has-two-eye-sockets-occupied-by = Две глазницы заняты вспышками.
# machine draft
you-can-remove-the-seated-flash-with = Вы можете снять { $a1 ->
        [es] установленные вспышки
       *[other] установленную вспышку
    } <b>ломом</b>.
# machine draft
already-has-both-flash-eyes-present = У { CASE($a1, "gen") } уже есть оба глаза-вспышки!
# machine draft
you-cant-use-a-broken-flash = Вы не можете использовать сломанную вспышку!
# machine draft
you-insert-the-flash-into-the-eye = Вы вставляете вспышку в глазницу.
# machine draft
you-remove-the-flash-from = Вы извлекаете вспышку из { CASE($a1, "gen") }.
# machine draft
there-is-no-flash-to-remove-from = В { CASE($a1, "pre") } нет вспышки, которую можно извлечь.
