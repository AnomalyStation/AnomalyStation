# machine draft
seems-like-they-could-use-a-bit = { CAPITALIZE(CASE($a1, "nom")) }: похоже, нужно ещё немного времени.
# machine draft
looks-like-they-can-be-harvested-about = { CAPITALIZE(CASE($a1, "nom")) }: похоже, урожай можно собрать ещё примерно { $a2 ->
    [one] { $a2 } раз
    [few] { $a2 } раза
   *[other] { $a2 } раз
    }.
# machine draft
looks-ready-to-be-harvested = { CAPITALIZE(CASE($a1, "nom")) }: похоже, можно собирать урожай.
# machine draft
looks-too-full-to-keep-feeding = Похоже, { CASE($a1, "nom") } уже слишком сыт{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }, чтобы есть дальше!
# machine draft
you-feed = Вы кормите { CASE($a1, "acc") }.
# machine draft
doesnt-seem-to-have-enough-to-harvest = Похоже, у { CASE($a1, "gen") } пока недостаточно ресурса «{ $a2 }» для сбора.
# machine draft
you-start-to-harvest-from = Вы начинаете собирать с { CASE($a2, "gen") }: { $a1 }...
# machine draft
you-harvest-some-from = Вы собираете с { CASE($a2, "gen") }: { $a1 }.
