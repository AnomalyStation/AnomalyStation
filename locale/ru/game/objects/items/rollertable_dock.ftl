# machine draft
the-dock-is = { $a1 ->
        [loaded] Док занят.
       *[empty] Док пуст.
    }
# machine draft
loaded = заряжено
# machine draft
empty = пусто
# machine draft
deploys = { CAPITALIZE(CASE($a1, "nom")) } разворачивает { CASE($a2, "acc") }.
# machine draft
you-deploy-the = вы разворачиваете { CASE($a1, "acc") }.
# machine draft
the-dock-is-empty = док пуст!
