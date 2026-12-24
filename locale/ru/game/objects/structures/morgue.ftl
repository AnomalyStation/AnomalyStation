# machine draft
s-door-wont-budge = Дверь { CASE($a1, "gen") } не поддаётся!
# machine draft
its-locked = Заперто.
# machine draft
that-doesnt-appear-to-have-a-tray = Похоже, у этого нет лотка.
# machine draft
you-lean-on-the-back-of-and = Вы упираетесь в заднюю часть { CASE($a1, "gen") } и начинаете выталкивать лоток... (это займёт около { $a2 }.)
# machine draft
you-hear-a-metallic-creaking-from = Вы слышите металлический скрип из { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# machine draft
the-speaker-is-alt-click-to-toggle = Динамик { $a1 ->
        [enabled] включён
       *[disabled] выключен
    }. Alt-клик, чтобы переключить.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enabled = включено
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disabled = выключено
# machine draft
you-turn-the-speaker-function = Вы { $a1 ->
        [on] включаете
       *[off] выключаете
    } функцию динамика.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
alert-system-overloaded = система оповещения перегружена
# machine draft
is-locked-against-you = { CAPITALIZE(CASE($a1, "nom")) } заблокирован{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } от вас.
# machine draft
you-hear-a-hollow-crackle = Вы слышите глухой треск.
# machine draft
you-hear-a-roar-as-the-crematorium = Вы слышите рёв, когда крематорий включается.
# machine draft
thats-not-connected-to-anything = Это ни к чему не подключено!
# machine draft
stuffs-into = { CAPITALIZE(CASE($a1, "nom")) } запихивает { CASE($a2, "acc") } в { CASE($a3, "acc") }.
# machine draft
open-close = Открыть или закрыть
# machine draft
disable-beeper = Отключить звуковой сигнал
# machine draft
enable-beeper = Включить звуковой сигнал
# machine draft
text = { CASE($a1, "nom") } - ({ $a2 })
    .gen = { CASE($a1, "gen") } - ({ $a2 })
    .dat = { CASE($a1, "dat") } - ({ $a2 })
    .acc = { CASE($a1, "acc") } - ({ $a2 })
    .ins = { CASE($a1, "ins") } - ({ $a2 })
    .pre = { CASE($a1, "pre") } - ({ $a2 })
    .gender = { GENDER($a1) }
