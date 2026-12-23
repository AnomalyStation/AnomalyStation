# machine draft
tears-into-you-for-your-unworthy-display = { CAPITALIZE(CASE($a1, "nom")) } набрасывается на вас за ваше недостойное проявление высокомерия!
# machine draft
you-can-perform-a-death-knell-using = Вы можете совершить похоронный звон с помощью { CASE($a1, "gen") } на человеке правым кликом. Если он был разумным (сейчас или когда-то), { CAPITALIZE(CASE($a2, "nom")) } усиливается после успешного похоронного звона.
# machine draft
seems-to-have-quite-a-bit-of = У { CASE($a1, "gen") }, похоже, довольно большой радиус. Вы, возможно, сможете бить предметы с большего расстояния.
# machine draft
is-empowered-and-humming-with-energy = { CAPITALIZE(CASE($a1, "nom")) } усилен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } и гудит от энергии.
# machine draft
is-sated-but-still-demands-more-perform = { CAPITALIZE(CASE($a1, "nom")) } насыщен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, но всё ещё требует большего. Совершите погребальный звон!
# machine draft
is-still-anticipating-the-strike-best-no = { CAPITALIZE(CASE($a1, "nom")) } неподвижен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }. Ждёт удара. Лучше не злить, лишая возможности отведать крови.
# machine draft
you-do-not-think-you-can-behead = Вы не думаете, что сможете обезглавить это существо...
# machine draft
there-is-no-head-to-reap = Нет головы, которую можно пожать.
# machine draft
a-pointless-existence-youll-get-no-benef = Бессмысленное существование. Вы не получите от этого похоронного звона никакой выгоды, кроме удовольствия обезглавить эту мерзость.
# machine draft
this-soul-is-almost-nonexistent-but-can = Эта душа почти не существует. Но { CAPITALIZE(CASE($a1, "nom")) } всё же может получить кое-что от этой жертвы. Марионетку.
# machine draft
begins-to-raise-above-s = { CAPITALIZE(CASE($a1, "nom")) } начинает поднимать { CASE($a2, "acc") } над { CASE($a4, "ins") } { CASE($a3, "gen") }.
# machine draft
begins-to-raise-aiming-to-slice-off = { CAPITALIZE(CASE($a1, "nom")) } начинает поднимать { CASE($a2, "acc") }, целясь отрубить вам { CASE($a3, "acc") }!
# machine draft
as-you-perform-the-death-knell-on = Когда вы совершаете погребальный звон над { CASE($a1, "ins") }, { CAPITALIZE(CASE($a2, "nom")) } обретает силу! На время...
# machine draft
shudders-and-rises-up-into-the-air = { CAPITALIZE(CASE($a1, "nom")) } содрогается и поднимается в воздух в бледно-зелёном сиянии!
# BandaStation: code/modules/mob/living/basic/space_fauna/revenant/revenant_abilities.dm
falls-back-to-the-ground-stationary-once = { CAPITALIZE(CASE($a1, "nom")) } падает обратно на землю и снова замирает.
# machine draft
swings-down-slicing-s-clean-off-you = { CAPITALIZE(CASE($a1, "nom")) } опускает { CASE($a2, "acc") }, начисто отсекая { $a4 } у { CASE($a3, "gen") }! Кажется, { CASE($a5, "nom") } набирает силу!
