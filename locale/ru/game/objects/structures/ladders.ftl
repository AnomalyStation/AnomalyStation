# machine draft
it-to-start-moving-up-to-start = { CAPITALIZE($a1) } — начать движение вверх; { $a2 } — начать движение вниз.
# BandaStation: code/game/objects/structures/ladders.dm
left-click = ЛКМ
# BandaStation: code/game/objects/structures/ladders.dm
right-click = ПКМ
# BandaStation: code/game/objects/structures/ladders.dm
is-torn-to-pieces-by-the-gravitational = { CAPITALIZE(CASE($a1, "nom")) } разрывается на части от гравитационной тяги!
# BandaStation: code/game/objects/structures/ladders.dm
doesnt-lead-anywhere = никуда не ведет!
# machine draft
cant-go-any-further = { $a1 ->
         [up] выше не подняться
        *[down] ниже не спуститься
    }
# BandaStation: code/game/objects/structures/ladders.dm
buckled-to-something-anchored = цель пристегнута к чему-то прикрученному!
# machine draft
climbing = { $a1 ->
         [up] подъём...
        *[down] спуск...
    }
# BandaStation: code/game/objects/structures/ladders.dm
theres-nothing-that-way = в этом направлении пусто!
# machine draft
climbs = { CAPITALIZE(CASE($a1, "nom")) } лезет { $a2 ->
         [up] вверх
        *[down] вниз
    } по { CASE($a3, "dat") }.
# machine draft
climbed = { $a1 ->
         [up] подъём окончен
        *[down] спуск окончен
    }
# machine draft
climb-down = Спуститься
# machine draft
climb-up = Подняться
