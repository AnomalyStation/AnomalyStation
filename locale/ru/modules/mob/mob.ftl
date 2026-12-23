# BandaStation: code/modules/mob/mob.dm
you-examine-closer-but-find-nothing-of = <i>Вы осматриваете { CASE($a1, "acc") } подробнее, но не находите ничего интересного...</i>
# BandaStation: code/modules/mob/mob.dm
something-is-there-but-you-cant-see = Тут что-то есть, но вы не видите это!
# BandaStation: code/modules/mob/mob.dm
your-hands-are-too-full-to-examine = Ваши руки заняты, чтобы осмотреть это!
# BandaStation: code/modules/mob/mob.dm
you-dont-have-a-free-hand-to = У вас нет свободной руки для осмотра этого!
# BandaStation: code/modules/mob/mob.dm
you-start-feeling-around-for-something = Вы начинаете прощупывать вокруг...
# machine draft
begins-feeling-around-for = {" "}{ CAPITALIZE(CASE($a1, "nom")) } начинает нащупывать { CASE($a2, "acc") }...
# BandaStation: code/modules/mob/mob.dm
you-cant-get-a-good-feel-for = Вы не можете ощупом понять, что это такое.
# BandaStation: code/datums/quirks/negative_quirks/social_anxiety.dm
you-make-eye-contact-with = Вы смотрите в глаза { $a1 }.
# BandaStation: code/modules/mob/mob.dm
makes-eye-contact-with-you = { CAPITALIZE(CASE($a1, "nom")) } смотрит вам в глаза.
# machine draft
your-other-hand-is-too-busy-holding = Ваша другая рука слишком занята: она держит { CASE($a1, "acc") }.
# BandaStation: code/modules/mob/mob.dm
someone-is-trying-to-revive-you-re = Кто-то пытается оживить вас. Вернитесь в свой труп, если хотите оживления!
# machine draft
pulses-red-as-absorbs-magic-energy = { CAPITALIZE(CASE($a1, "nom")) } пульсиру{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } красным, пока { CASE($a2, "nom") } поглоща{ GENDER($a2) ->
        [plural] ют
       *[other] ет
    } магическую энергию!
# BandaStation: code/modules/mob/mob.dm
you = вас
# machine draft
starts-to-glow-as-emits-a-halo = { CAPITALIZE(CASE($a1, "nom")) } начина{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    } светиться, когда { CASE($a2, "nom") } излуча{ GENDER($a2) ->
        [plural] ют
       *[other] ет
    } ореол света!
# machine draft
a-feeling-of-warmth-washes-over-as = Волна тепла накрывает { CASE($a1, "acc") }, пока лучи света окружают ваше тело и защищают вас!
# machine draft
forehead-shines-as-repulses-magic-from-t = Лоб { CASE($a1, "gen") } сияет, пока { CASE($a2, "nom") } отража{ GENDER($a2) ->
        [plural] ют
       *[other] ет
    } магию, направленную в разум!
# machine draft
a-thing = какая-то... штука?
# BandaStation: code/modules/mob/mob.dm
you-cant-write-with = Вы не можете писать с помощью { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/mob.dm
you-try-to-write-but-dont-know = Вы пытаетесь писать, но вы же не умеете писать!
# BandaStation: code/modules/mob/mob.dm
its-too-dark-in-here-to-write = Здесь слишком темно для письма!
# BandaStation: code/modules/mob/mob.dm
you-try-to-write-but-doesnt-work = Вы пытаетесь писать с помощью { CASE($a1, "gen") }, но нужна гравитация!
# BandaStation: code/modules/mob/mob.dm
you-try-to-read-but-cant-comprehend = Вы пытаетесь прочитать { CASE($a1, "acc") }, но ничего не понимаете.
# BandaStation: code/modules/mob/mob.dm
its-too-dark-in-here-to-read = Здесь слишком темно, чтобы читать!
# machine draft
you-have-no-mind = У вас нет разума!
# machine draft
you-have-to-be-in-the-current = {" "}Вы должны хотя бы в какой-то момент быть в текущем раунде, чтобы иметь его.
# machine draft
you-can-examine-closer = <i>Вы можете <a href=byond://?src={ $a1 };run_examinate={ $a2 }>осмотреть</a> { CASE($a3, "acc") } внимательнее...</i>
# machine draft
you-have-been-dead-for = Вы мертвы уже { $a1 }.
# machine draft
you-must-wait-to-respawn = Чтобы возродиться, нужно подождать { $a1 }!
# machine draft
an-intense-magical-aura-pulses-around-as = Вокруг { $a1 ->
        [you] вас
       *[other] { CASE($a1, "gen") }
    } пульсирует мощная магическая аура и рассеивается в воздухе!
# machine draft
a-feeling-of-cold-splashes-on-as = { $a1 ->
        [you] Вас
       *[other] { CAPITALIZE(CASE($a1, "acc")) }
    } обдаёт холодом — ваш лоб отражает магию, проникающую в разум!
# machine draft
text-2 = <b>{ CAPITALIZE(CASE($a1, "nom")) }</b> { $a2 }
# machine draft
you-can-almost-hear-something = <I>... Вы почти что-то слышите ...</I>
# machine draft
respawn = Возродиться
