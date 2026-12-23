# BandaStation: code/modules/projectiles/guns/magic/wand.dm
has-no-effect-on = { CAPITALIZE(CASE($a1, "nom")) } не оказывает эффекта на { CASE($a2, "pre") }!
# BandaStation: code/datums/brain_damage/mild.dm
you-feel-great = Вы чувствуете себя прекрасно!
# machine draft
you-irradiate-yourself-with-pure-negativ = Вы облучаете себя чистой отрицательной энергией! { $a1 }
# machine draft
do-not-pass-go-do-not-collect = Не проходите мимо. Не собирайте 200 зорков.
# machine draft
you-feel-more-confident-in-your-spell = Вы чувствуете себя увереннее в своих навыках колдовства.
# machine draft
you-die = Вы умираете...
# machine draft
do-you-want-your-possessions-identified = Хотите, чтобы ваши вещи опознали?
# machine draft
but-if-anything-look-healthier-than-befo = ...но, пожалуй, { WORD($a1) } выгляд{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } даже здоровее, чем раньше.
# machine draft
you-irradiate-yourself-with-pure-positiv = Вы облучаете себя чистой положительной энергией! { $a1 }
# machine draft
you-feel-vaguely-more-open-with-your = Вы чувствуете себя несколько более открытым в своих чувствах.
# machine draft
i-cant-take-it-any-more = Я больше не вынесу!!
# machine draft
i-cant-do-this-any-more = Я больше не могу!!
# machine draft
i-dont-want-to-live-in-this = Я не хочу жить в этом мире!!
# machine draft
i-wish-i-was-dead = Лучше бы я умер!!
# machine draft
nothing-matters-to-me-any-more = Мне больше ничто не важно!!
# machine draft
someone-please-kill-me = Кто-нибудь, убейте меня!!
# machine draft
the-pain-is-unbearable = Боль невыносима!!
# machine draft
s-chest-swings-open-like-a-door = Грудь { CASE($a1, "gen") } распахивается, как дверь!
# machine draft
the-world-grows-large = Мир становится огромным...
# machine draft
shrinks-into-nothing = { CAPITALIZE(CASE($a1, "nom")) } сжимается в ничто!
# machine draft
you-shrink-into-nothing = Вы сжимаетесь в ничто!
# machine draft
name-doubt = { CAPITALIZE(CASE($a1, "nom")) }?
    .gen = { CASE($a1, "gen") }?
    .dat = { CASE($a1, "dat") }?
    .acc = { CASE($a1, "acc") }?
    .ins = { CASE($a1, "ins") }?
    .pre = { CASE($a1, "pre") }?
    .gender = { GENDER($a1) }
