# machine draft
use-a-sheet-of-iron-to-convert = Используйте лист железа, чтобы превратить это в сантехнически совместимый бак.
# machine draft
its-tap-looks-like-it-could-be = Похоже, его кран можно <b>открутить</b> ключом.
# machine draft
its-tap-is-wrenched-open = Его кран <b>откручен</b> и открыт!
# machine draft
there-is-some-kind-of-device-rigged = К баллону <b>примотано</b> какое-то устройство!
# machine draft
it-looks-like-you-could-rig-a = Похоже, вы могли бы <b>примотать</b> устройство к баллону.
# machine draft
another-device-is-in-the-way = мешает другое устройство!
# machine draft
attaching-rig = крепление снасти...
# machine draft
attached-rig = установка присоединена
# machine draft
detaching-rig = снятие снасти...
# machine draft
detached-rig = установка отсоединена
# machine draft
ruptures = { CAPITALIZE(CASE($a1, "nom")) } лопается!
# machine draft
explodes = { CAPITALIZE(CASE($a1, "nom")) } взрывается!
# machine draft
tap = кран { $a1 ->
        [opened] открыт
       *[closed] закрыт
    }
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# BandaStation: code/game/machinery/_machinery.dm
closed = закрыта
# machine draft
your-is-already-full = Ваш { CASE($a1, "nom") } уже полон!
# machine draft
refills = { CAPITALIZE(CASE($a1, "nom")) } заправляет { CASE($a3, "acc") }.
# machine draft
you-refill = Вы заправляете { CASE($a1, "acc") }.
# machine draft
is-out-of-fuel = { CAPITALIZE(CASE($a1, "nom")) } без топлива!
# machine draft
catastrophically-fails-at-refilling = { CAPITALIZE(CASE($a1, "nom")) } с треском проваливает заправку { CASE($a3, "gen") }!
# machine draft
that-was-stupid-of-you = Это было глупо с вашей стороны.
# machine draft
its-pepper-time-bitch = ВРЕМЯ ПЕРЦА, СУКА!
# machine draft
there-are-paper-cups-left = Осталось бумажных стаканчиков: { $a1 }.
# machine draft
there-is-one-paper-cup-left = Остался один бумажный стаканчик.
# machine draft
there-are-no-paper-cups-left = Бумажных стаканчиков не осталось.
# machine draft
un-tipping = возврат в вертикальное положение...
# machine draft
removing-jug = снятие кувшина...
# machine draft
there-arent-any-cups-left = Стаканчики закончились!
# machine draft
takes-a-cup-from = { CAPITALIZE(CASE($a1, "nom")) } берёт стаканчик из { CASE($a2, "gen") }.
# machine draft
you-take-a-paper-cup-from = Вы берёте бумажный стаканчик из { CASE($a1, "gen") }.
# machine draft
its-already-tipped = уже опрокинуто!
# machine draft
its-anchored = оно закреплено!
# machine draft
its-tipped = опрокинуто!
# machine draft
replacing-jug = замена кувшина...
# BandaStation: code/datums/components/bayonet_attachable.dm
attached = прикрепление
# machine draft
flips-on-its-side-and-spills-everywhere = { CAPITALIZE(CASE($a1, "nom")) } опрокидывается на бок и всё разливает!
# machine draft
stationary = { GENDER($a1) ->
        [female] стационарная
        [neuter] стационарное
        [plural] стационарные
       *[male] стационарный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] стационарной
        [neuter] стационарного
        [plural] стационарных
       *[male] стационарного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] стационарной
        [neuter] стационарному
        [plural] стационарным
       *[male] стационарному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] стационарную
        [neuter] стационарное
        [plural] стационарные
       *[male] стационарный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] стационарной
        [neuter] стационарным
        [plural] стационарными
       *[male] стационарным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] стационарной
        [neuter] стационарном
        [plural] стационарных
       *[male] стационарном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
