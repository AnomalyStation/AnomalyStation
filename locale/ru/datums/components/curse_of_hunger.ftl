# machine draft
looks-sick-from-something-it-ate = { CAPITALIZE(CASE($a1, "nom")) } выглядит нездорово от съеденного.
# machine draft
hungers-for-something-to-eat = { CAPITALIZE(CASE($a1, "nom")) } жаждет чего-нибудь съесть...
# machine draft
begins-to-move-on-own = { CAPITALIZE(CASE($a1, "nom")) } начинает двигаться сам{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }...
# machine draft
eats-something-from-and-looks-afterwards = { CAPITALIZE(CASE($a1, "nom")) } съедает что-то у { CASE($a2, "gen") } и после этого выглядит { $a3 ->
        [queasy] так, будто подступает тошнота
        [sick] нездорово
        [iffy] неважно
       *[unwell] скверно
    }!
# machine draft
eats-your-to-sate-hunger-and-looks = { CAPITALIZE(CASE($a1, "nom")) } съедает у вас { CASE($a2, "acc") }, чтобы утолить свой голод, и после этого выглядит { $a4 ->
        [queasy] так, будто подступает тошнота
        [sick] нездорово
        [iffy] неважно
       *[unwell] скверно
    }!
# machine draft
eats-something-from-to-sate-hunger = { CAPITALIZE(CASE($a1, "nom")) } съедает что-то у { CASE($a2, "gen") }, чтобы утолить свой голод.
# machine draft
eats-your-to-sate-hunger = { CAPITALIZE(CASE($a1, "nom")) } съедает у вас { CASE($a2, "acc") }, чтобы утолить свой голод.
# machine draft
nibbles-on = { CAPITALIZE(CASE($a1, "nom")) } грызёт { CASE($a2, "acc") }.
# machine draft
nibbles-on-you = { CAPITALIZE(CASE($a1, "nom")) } грызёт вас!
# BandaStation: code/modules/mob/living/carbon/alien/alien_defense.dm
bites = { CAPITALIZE(CASE($a1, "nom")) } кусает { CASE($a2, "acc") }!
# machine draft
bites-you-to-sate-hunger = { CAPITALIZE(CASE($a1, "nom")) } кусает вас, чтобы утолить свой голод!
