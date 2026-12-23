# machine draft
this-one-has-a-rating-of = {" "}Рейтинг этого: { $a1 }{ $a2 }.
# machine draft
and-you-should-not-swallow-it = , и это не стоит глотать
# machine draft
this-seems-to-be-faulty = Похоже, { $a1 } неисправен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
the-charge-meter-reads = Индикатор заряда показывает { $a1 }%.
# machine draft
chickens-out = { CAPITALIZE(CASE($a1, "nom")) } трусит!
# machine draft
theres-not-enough-charge-in-to-kill = В { CASE($a1, "pre") } недостаточно заряда, чтобы убить вас!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
out-of-charge = не хватает заряда!
# machine draft
you-begin-clumsily-channeling-power-from = Вы неуклюже начинаете направлять энергию из { CASE($a1, "gen") } в своё тело.
# BandaStation: code/modules/power/apc/apc_attack.dm
stomach-removed = желудок извлечён!?
# BandaStation: code/modules/power/apc/apc_attack.dm
your-charge-is-full = ваш заряд полон!
# machine draft
is-licking-the-electrodes-of-it-looks = { CAPITALIZE(CASE($a1, "nom")) } лижет электроды { CASE($a2, "gen") }! Похоже на попытку самоубийства!
