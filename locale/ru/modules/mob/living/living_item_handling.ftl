# machine draft
you-gently-let-go-of = Вы осторожно отпускаете { CASE($a1, "acc") }.
# machine draft
text = { $a1 } { $a2 }{ $a3 } { $a4 }{ $a5 }
# machine draft
you = Вы { $a1 } { $a2 }{ $a3 }
# BandaStation: code/modules/mob/living/living_item_handling.dm
youre-already-offering-something = Вы уже передаёте что-то!
# BandaStation: code/modules/mob/living/living_item_handling.dm
youre-unable-to-offer-anything-in-your = Вы не можете передать что-то в вашем положении!
# BandaStation: code/modules/mob/living/living_item_handling.dm
youre-not-holding-anything-to-offer = Вы не держите ничего, чтобы передать!
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-try-to-take-from-yourself-but = Вы пытаетесь взять { CASE($a1, "acc") } у себя, но не смогли.
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-take-from-yourself = Вы берёте { CASE($a1, "acc") } у себя
# machine draft
unable-to-take-anything-in-current-state = { CAPITALIZE(CASE($a1, "nom")) } не может ничего взять в своём нынешнем состоянии!
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-have-to-be-beside = Вы должны быть рядом для передачи!
# machine draft
cant-hold-anything-you-offer = { CAPITALIZE(CASE($a1, "nom")) } не может удержать то, что вы предлагаете!
# BandaStation: code/modules/mob/living/living_item_handling.dm
theres-nobody-beside-you-to-take-it = Рядом с вами нет никого, кто мог бы взять это!
# BandaStation: code/modules/mob/living/living_item_handling.dm
offers-something = предлагает что-то
# machine draft
is-offering = { CAPITALIZE(CASE($a1, "nom")) } предлагает { $a2 }{ $a3 }.
# machine draft
you-offer = Вы предлагаете { CASE($a1, "acc") }{ $a2 }.
# BandaStation: code/modules/mob/living/living_item_handling.dm
youre-unable-to-take-anything-in-your = Вы не можете ничего взять в вашем положении!
# BandaStation: code/modules/mob/living/living_item_handling.dm
is-out-of-range = { $a1 } вне досягаемости!
# machine draft
is-no-longer-holding-the-item-they = { CAPITALIZE(CASE($a1, "nom")) } больше не держит предмет, который предлагал!
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-have-no-empty-hands = У вас нет пустых рук!
# machine draft
tries-to-hand-over-but-its-stuck = { CAPITALIZE(CASE($a1, "nom")) } пытается передать { CASE($a2, "acc") }, но { GENDER($a2) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } прилип{ GENDER($a2) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    } к { GENDER($a1) ->
       *[male] нему
        [female] ней
        [neuter] нему
        [plural] ним
    }....
# BandaStation: code/modules/mob/living/living_item_handling.dm
takes-from = { $a1 } берёт { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-take-from = Вы берёте { CASE($a1, "acc") } от { CASE($a2, "gen") }.
