# machine draft
you-gently-let-go-of = Вы осторожно отпускаете { CASE($a1, "acc") }.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [toss] кидает
        [hurl] швыряет
        [chuck] запускает
        [fling] мечет
        [yeet] запуливает
        [flick] щелчком отправляет
       *[throw] бросает
    } { CASE($a4, "acc") }.
# machine draft
you = Вы { $a1 ->
        [toss] кидаете
        [hurl] швыряете
        [chuck] запускаете
        [fling] мечете
        [yeet] запуливаете
        [flick] щелчком отправляете
       *[throw] бросаете
    } { CASE($a2, "acc") }.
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
unable-to-take-anything-in-current-state = { WORD($a1) } не мо{ GENDER($a1) ->
        [plural] гут
       *[other] жет
    } ничего взять в своём нынешнем состоянии!
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-have-to-be-beside = Вы должны быть рядом для передачи!
# machine draft
cant-hold-anything-you-offer = { WORD($a1) } не мо{ GENDER($a1) ->
        [plural] гут
       *[other] жет
    } удержать то, что вы предлагаете!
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
is-out-of-range = { CAPITALIZE($a1) } вне досягаемости!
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
takes-from = { CAPITALIZE($a1) } берёт { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/living_item_handling.dm
you-take-from = Вы берёте { CASE($a1, "acc") } от { CASE($a2, "gen") }.
