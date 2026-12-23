# machine draft
alt-click-to-take-a-candy-corn = Alt-клик, чтобы взять конфету.
# machine draft
candy-time = Время конфет
# machine draft
a-candy-corn-was-just-taken-you = Кэнди-корн только что взяли! Подождите пару минут, чтобы не опустошить запас.
# machine draft
you-slip-a-candy-corn-from = Вы достаёте конфету-кукурузу из { CASE($a1, "gen") }.
# machine draft
strings = { CAPITALIZE(CASE($a1, "nom")) } струны...
# machine draft
loosening = ослабление
# machine draft
tightening = затягивание
# machine draft
strings-2 = { CAPITALIZE(CASE($a1, "nom")) } струны
# machine draft
tightened = затянуто
# machine draft
loosened = ослаблено{" "}
# machine draft
use-in-hand-to-the-strings = Используйте в руке, чтобы { $a1 } струны.
# machine draft
loosen = ослабить
# machine draft
tighten = затянуть
# machine draft
is-donning-it-looks-like-trying-to = { CAPITALIZE(CASE($a1, "nom")) } надевает { CASE($a2, "acc") }! Похоже, { CAPITALIZE(CASE($a3, "nom")) } пытается стать шеф-поваром.
# machine draft
climbs-into-an-imaginary-oven = { CAPITALIZE(CASE($a1, "nom")) } залезает в воображаемую печь!
# machine draft
the-prefix-is-and-you-can-change = Префикс: <b>{ $a1 }</b>, его можно изменить Alt-кликом!{"\u000A"}
# machine draft
you-can-remove-by-saying = Вы можете удалить { CASE($a1, "acc") }, сказав <b>"{ $a2 } { $a3 }"</b>!
# machine draft
drops-into-the-hands-of = { CAPITALIZE(CASE($a1, "nom")) } роняет { CASE($a2, "acc") } в руки { CASE($a3, "gen") }!
# machine draft
cant-put-in-hands = нельзя взять в руки!
# machine draft
full = полно!
# BandaStation: code/datums/storage/storage.dm
too-big = не помещается!
# machine draft
what-is-the-activation-phrase = Какова фраза активации?
# machine draft
activation-phrase = Фраза активации
# machine draft
you-install-into-the-slot-of = Вы устанавливаете { CASE($a1, "acc") } в слот { CASE($a2, "gen") } у { CASE($a3, "gen") }.
# machine draft
what-item-do-you-want-to-remove = Какой предмет вы хотите убрать?
# machine draft
item-removal = Удаление предмета
# machine draft
what-should-be-the-new-prefix = Каким должен быть новый префикс?
# machine draft
activation-prefix = Префикс активации
# machine draft
you-set-the-voice-circuit-to-the = Вы переключаете голосовую схему в среднее положение.
# machine draft
you-set-the-voice-circuit-to-the-2 = Вы устанавливаете голосовую схему в последнее положение.
# machine draft
you-set-the-voice-circuit-to-the-3 = Вы переключаете голосовую схему в первое положение.
# machine draft
you-broke-the-voice-circuit = Вы сломали голосовую схему!
# machine draft
in-a-properly-lit-room-you-can = В хорошо освещённой комнате вы можете использовать это, чтобы осмотреть глаза, уши и рот людей <i>ближе</i>.
# machine draft
you-attempt-to-use-your-to-examine = Вы пытаетесь использовать { CASE($a1, "acc") }, чтобы лучше осмотреть голову { CASE($a2, "gen") }... но слишком темно. Надо было вложиться в налобный фонарь.
# machine draft
you-attempt-to-use-your-to-examine-2 = Вы пытаетесь использовать { CASE($a1, "acc") }, чтобы лучше осмотреть голову { CASE($a2, "gen") }... но { $a3 } повёрнут{ GENDER($a3) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } не в ту сторону.
# machine draft
you-examine-s-head-closer-with-your = Вы внимательнее осматриваете голову { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }, вы замечаете { $a3 } { $a4 }...
# machine draft
you-cant-see-mouth = {"\u0009"}Вы не видите рот { CASE($a1, "gen") }.
# machine draft
pill-in-mouth-and = {"\u0009"}{ $a1 } { $a1 ->
        [one] таблетка
       *[few] таблетки
        [many] таблеток
    } во рту у { CASE($a2, "gen") }, а также { $a3 }.
# machine draft
pill-in-mouth-but-oddly-no-tongue = {"\u0009"}{ $a1 } { $a1 ->
        [one] таблетка
       *[few] таблетки
        [many] таблеток
    } во рту у { CASE($a2, "gen") }, но почему-то нет языка.
# machine draft
in-mouth-go-figure = {"\u0009"}{ CAPITALIZE(CASE($a1, "nom")) } во рту { CASE($a2, "gen") } - надо же.
# machine draft
no-tongue-in-mouth-oddly-enough = {"\u0009"}Во рту { CASE($a1, "gen") } нет языка, как ни странно.
# machine draft
you-cant-see-ears = {"\u0009"}Вы не видите { CASE($a1, "gen") } уши.
# machine draft
damaged-eardrums-in-ear-canals = {"\u0009"}Повреждены барабанные перепонки в { $a1 } ушных каналах.
# machine draft
a-set-of = {"\u0009"}Набор { $a1 }{ $a2 }.
# machine draft
healthy = здоровый{" "}
# machine draft
no-eardrums-and-empty-ear-canals-how = {"\u0009"}Нет барабанных перепонок и ушные каналы пусты... как странно.
# machine draft
you-cant-see-eyes = {"\u0009"}Вы не видите { CASE($a1, "gen") } глаза.
# machine draft
a-pair-of = {"\u0009"}Пара { $a1 }{ $a2 }.
# machine draft
empty-eye-sockets = {"\u0009"}Пустые глазницы.
# machine draft
text = <i>{ $a1 }</i>
# machine draft
you-can-put-items-inside-and-get = Внутрь можно класть предметы и доставать их, произнеся фразу или используя в руке!
# machine draft
you-adjust-voice-circuit-but-nothing-hap = Вы настраиваете голосовую схему, но ничего не происходит — вероятно, она сломана.
