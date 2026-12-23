# machine draft
the-locking-mechanism-gears-are-wrenched = Шестерни запирающего механизма <b>закреплены гаечным ключом</b> на месте.
# machine draft
must-be-open = должно быть открыто!
# machine draft
resetting-lock = сброс замка...
# machine draft
you-begin-resetting-the-lock-for-youll = Вы начинаете сбрасывать замок { CASE($a1, "gen") }. Вам нужно задать { $a2 } { $a2 ->
        [one] цифру
       *[few] цифры
        [many] цифр
    }.
# machine draft
set-tumbler-0-99 = Задать барабан №{ $a1 } (0-99):
# machine draft
set-lock = Задать замок
# machine draft
reset-cancelled = сброс отменён!
# machine draft
reset-interrupted = сброс прерван!
# machine draft
you-successfully-reset-the-lock-for-the = Вы успешно сбросили замок { CASE($a1, "gen") }. Новая комбинация: { $a2 }.
# machine draft
lock-set = замок установлен!
# machine draft
you-cant-put-into-the-safe-while = Вы не можете положить { CASE($a1, "acc") } в сейф, пока он закрыт!
# machine draft
wont-fit-in = { CAPITALIZE(CASE($a1, "nom")) } не помещается в { CASE($a2, "acc") }.
# machine draft
is-stuck-to-your-hand-you-cannot = { CAPITALIZE(CASE($a1, "nom")) } прилип{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к вашей руке, вы не можете положить { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } в сейф!
# BandaStation: code/modules/food_and_drinks/machinery/oven.dm
you-put-in = Вы помещаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
it-looks-a-little-banged-up = {"\u000A"}Оно выглядит слегка потрёпанным.
# machine draft
its-pretty-heavily-damaged = {"\u000A"}Он сильно повреждён.
# machine draft
the-lock-seems-to-be-broken = {"\u000A"}Замок, похоже, сломан.
# machine draft
you-cannot-open-as-its-lock-is = Вы не можете открыть { CASE($a1, "acc") }, его замок заперт!
# machine draft
you = Вы { $a1 ->
        [close] закрываете
       *[open] открываете
    } { CASE($a2, "acc") }.
# BandaStation: code/modules/mob/living/carbon/human/human_stripping.dm
close = перекрыть
# BandaStation: code/game/objects/items/storage/lockbox.dm
open = открыть
# machine draft
the-dial-will-not-turn-as-the = Диск не поворачивается, механизм уничтожен!
# machine draft
text = { $a1 ->
         [Spring] Дзынь
         [Sprang] Бзынь
         [Sproing] Пиу-у
         [Clunk] Лязг
        *[Krunk] Хрясь
    }!
# machine draft
the-sounds-from-are-too-fast-and = Звуки { CASE($a1, "gen") } слишком быстрые и сливаются.
# machine draft
reset-lock = Сбросить замок
