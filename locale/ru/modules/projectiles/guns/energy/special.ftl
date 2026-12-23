# machine draft
is-charged = { CAPITALIZE(CASE($a1, "nom")) } заряжен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } на { $a2 }%.
# machine draft
already-fully-charged = уже полностью заряжено!
# machine draft
cell-recharged = батарея заряжена
# machine draft
concentrated-plasma-discharges-from-onto = Концентрированная плазма выплёскивается из { CASE($a1, "gen") } на { CASE($a2, "acc") }, обжигая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }!
# machine draft
malfunctions-spewing-concentrated-plasma = { CAPITALIZE(CASE($a1, "nom")) } даёт сбой, выплёвывая на вас концентрированную плазму! Она обжигает!
# machine draft
no-cell-inserted = батарея не вставлена!
# BandaStation: code/modules/mod/modules/modules_ninja.dm
not-enough-charge = недостаточно заряда!
# machine draft
is-not-hot-enough-to-complete-this = { CAPITALIZE(CASE($a1, "nom")) } недостаточно горяч для выполнения этой задачи!
# machine draft
left-click-to-fire-blue-wormholes-and = <b>Левый клик</b> - выпустить синие червоточины, <b><font color=orange>правый клик</font></b> - оранжевые.
# machine draft
already-has-a-core = уже есть ядро!
# machine draft
the-display-says-no-core-installed = На дисплее написано 'ЯДРО НЕ УСТАНОВЛЕНО'.
# machine draft
electricity-arcing-to-stock = электрическая дуга бьёт в заготовку!
# machine draft
stock = приклад { $a1 ->
        [unfolded] разложен
       *[folded] сложен
    }
# machine draft
unfolded = разложено
# machine draft
folded = сложено
# machine draft
it-has-infinite-coins-available-for-use = В нём доступно бесконечное количество монет.
# machine draft
you-dont-have-any-coins-right-now = У вас сейчас нет монет!
# machine draft
flips-a-coin-towards = { CAPITALIZE(CASE($a1, "nom")) } подбрасывает монету в сторону { CASE($a2, "gen") }!
# machine draft
you-flip-a-coin-towards = Вы подбрасываете монету в сторону { CASE($a1, "gen") }!
# machine draft
you-insert-into-the-wormhole-projector-a = Вы вставляете { CASE($a1, "acc") } в проектор червоточин, и оружие тихо оживает с гудением.
# machine draft
you-insert-into-the-gravitational-manipu = Вы вставляете { CASE($a1, "acc") } в гравитационный манипулятор, и оружие тихо оживает с гудением.
# machine draft
it-currently-has-out-of-coins-and = Сейчас монет: { $a1 } из { $a2 }, перезарядка каждой занимает { $a3 } сек.
