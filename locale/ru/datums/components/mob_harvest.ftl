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
