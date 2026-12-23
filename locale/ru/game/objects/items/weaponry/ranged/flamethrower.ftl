# machine draft
is-now = { CAPITALIZE(CASE($a1, "nom")) } теперь { $a2 ->
         [secured] закреплён
        *[unsecured] не закреплён
    }!
# BandaStation: code/datums/components/bayonet_attachable.dm
attached = прикрепление
# machine draft
you-swap-the-plasma-tank-in = Вы меняете плазменный баллон в { CASE($a1, "pre") }!
# machine draft
you-remove-the-plasma-tank-from = Вы вынимаете плазменный баллон из { CASE($a1, "gen") }!
# machine draft
has-attached-alt-click-to-remove-it = К { CASE($a1, "dat") } прикреплён { CASE($a2, "nom") }. Alt-клик, чтобы снять.
# machine draft
attach-a-plasma-tank-first = Сначала присоедините плазменный баллон!
# machine draft
secure-the-igniter-first = Сначала закрепите воспламенитель!
# machine draft
you = Вы { $a1 ->
         [extinguish] гасите
        *[ignite] зажигаете
    } { CASE($a2, "acc") }!
# machine draft
hits-the-fuel-tank-on-s-rupturing = { CAPITALIZE(CASE($a1, "nom")) } попадает в топливный бак { CASE($a2, "gen") } { CASE($a3, "gen") }, разрывая его! Какой выстрел!
# machine draft
you-cant-bring-yourself-to-fire-you = Вы не можете заставить себя выстрелить из { CASE($a1, "gen") }! Вы не хотите никому навредить...
