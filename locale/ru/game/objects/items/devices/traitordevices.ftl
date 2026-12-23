# machine draft
the-mind-batterer-has-been-burnt-out = Разрушитель разума сгорел!
# machine draft
you-feel-a-tremendous-paralyzing-wave-fl = Вы чувствуете, как огромная парализующая волна заливает ваш разум.
# machine draft
you-feel-a-sudden-electric-jolt-travel = Вы чувствуете внезапный электрический разряд в голове.
# machine draft
you-trigger = Вы запускаете { CASE($a1, "acc") }.
# machine draft
s-clothing-is-fully-protecting-from-irra = Одежда { CASE($a1, "gen") } полностью защищает { CASE($a2, "acc") } от облучения!
# machine draft
successfully-irradiated = { CAPITALIZE(CASE($a1, "nom")) } успешно облучён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
the-radioactive-microlaser-is-still-rech = Радиоактивный микролазер всё ещё перезаряжается.
# machine draft
stealth-mode-engaged = режим скрытности включён
# machine draft
stealth-mode-disengaged = режим скрытности отключён
# machine draft
release-disruptor-wave = Выпустить волну подавителя
# machine draft
toggle = Переключить
# BandaStation: code/modules/station_goals/meteor_shield.dm
on-cooldown = на перезарядке!
# machine draft
disruptor-wave-released = волна дезинтегратора выпущена!
# machine draft
you-release-a-disruptor-wave-disabling-a = Вы испускаете волну-подавитель, отключая все ближайшие радиоустройства.
# machine draft
you = Вы { $a1 ->
        [deactivate] выключаете
       *[activate] включаете
    } { CASE($a2, "acc") }.
# machine draft
deactivate = деактивировать
# machine draft
activate = активировать
# machine draft
the-jammer = { $a1 ->
        [deactivated] глушилка выключена
       *[activated] глушилка включена
    }
# BandaStation: code/__HELPERS/roundend.dm
deactivated = деактивирован
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
activated = активирован
# machine draft
out-of-reach = вне досягаемости!
# machine draft
radio-disrupted = радио нарушено!
# machine draft
you-can-repair-it-by-left-clicking = Вы можете починить его, щёлкнув <b>левой кнопкой</b> боевым гаечным ключом.
# machine draft
you-can-fold-it-by-right-clicking = Вы можете сложить его, щёлкнув <b>правой кнопкой</b> боевым гаечным ключом.
# BandaStation: code/game/objects/structures/table_frames.dm
deconstructing = разборка...
# machine draft
deconstructed = разобрано!
# machine draft
already-repaired = уже починено!
# BandaStation: code/modules/power/apc/apc_tool_act.dm
repairing = ремонтируем...
# machine draft
repaired = отремонтировано!
# machine draft
you-prime-the-penbang = Вы взводите ручку-бомбу! { $a1 }!
# machine draft
upon-closer-inspection-you-notice-a-dagg = При ближайшем рассмотрении вы замечаете кинжал, вонзённый в подошву.
# machine draft
you-release-a-directed-disruptor-wave-di = Вы выпускаете направленную волну подавителя, отключая все радиоустройства на { CASE($a1, "pre") }.
