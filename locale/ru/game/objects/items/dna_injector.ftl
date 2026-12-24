# machine draft
you-cant-modify-s-dna-while-dead = Вы не можете изменять ДНК { CASE($a1, "gen") }, пока { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } мёртв{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# BandaStation: code/game/turfs/closed/walls.dm
you-dont-have-the-dexterity-to-do = У вас недостаточно ловкости для этого!
# machine draft
this-injector-is-used-up = Этот инжектор использован!
# machine draft
is-trying-to-inject-with = { CAPITALIZE(CASE($a1, "nom")) } пытается ввести { CASE($a2, "dat") } { CASE($a3, "acc") }!
# machine draft
is-trying-to-inject-you-with = { CAPITALIZE(CASE($a1, "nom")) } пытается вколоть вам { CASE($a2, "acc") }!
# machine draft
injects-with-the-syringe-with = { CAPITALIZE(CASE($a1, "nom")) } вводит { CASE($a2, "dat") } { CASE($a3, "acc") } из шприца!
# machine draft
injects-you-with-the-syringe-with = { CAPITALIZE(CASE($a1, "nom")) } вводит вам из шприца { CASE($a2, "acc") }!
# machine draft
you-inject-yourself-with = Вы делаете себе укол { CASE($a1, "gen") }.
# machine draft
it-appears-that-does-not-have-compatible = Похоже, у { CASE($a1, "gen") } несовместимая ДНК.
# machine draft
this-one-is-used-up = Этот уже использован.
# machine draft
text = { WORD($a1) }{ WORD($a2) }
