# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
the-blob-attacks = Блоб атакует!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
threatening-to-sever-it-entirely = , угрожая оторвать конечность!
# machine draft
through-to-the = , { $a1 } до { CASE($a2, "gen") }
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
slicing = прорезая
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
piercing = пронзая
# machine draft
at-the-remaining = , { $a1 ->
        [slicing] рассекая
       *[piercing] пронзая
    } уцелевшие ткани: { $a2 }
# machine draft
with = { CAPITALIZE(CASE($a1, "acc")) } { WORD($a2) }{ $a3 } { CASE($a4, "nom") }{ $a5 }!
# machine draft
youre-with = Вас { WORD($a1) }{ $a2 } { CASE($a3, "nom") }{ $a4 }!
# machine draft
you-with = Вы { WORD($a1) } { CASE($a2, "acc") }{ $a3 } с помощью { CASE($a4, "gen") }{ $a5 }!
# machine draft
with-2 = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }{ $a4 } с помощью { CASE($a5, "gen") }{ $a6 }!
# machine draft
you-with-2 = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } вас{ $a3 } с помощью { CASE($a4, "gen") }{ $a5 }!
# machine draft
you-yourself-with = Вы { WORD($a1) } себя{ $a2 } с помощью { CASE($a3, "gen") }{ $a4 }!
# machine draft
you-cant-put-out-with-just-your = Вы не можете потушить { CASE($a1, "acc") } одними голыми руками!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-need-to-unbuckle-first-to-do = Для начала вам нужно отстегнуть { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
shakes-trying-to-get-up = { CAPITALIZE(CASE($a1, "nom")) } трясет { CASE($a2, "acc") }, пытаясь { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } поднять!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-hear-the-rustling-of-clothes = Вы слышите шорох одежды.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-shake-trying-to-pick-up = Вы трясете { CASE($a1, "acc") }, пытаясь { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } поднять!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
shakes-you-to-get-you-up = { CAPITALIZE(CASE($a1, "nom")) } трясет вас, чтобы вас поднять!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
gives-a-pat-on-the-head-to = { CAPITALIZE(CASE($a1, "nom")) } гладит { CASE($a2, "acc") } по голове, чтобы поднять { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-hear-a-soft-patter = Вы слышите тихое поглаживание.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-give-a-pat-on-the-head = Вы гладите { CASE($a1, "acc") } по голове, чтобы поднять { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
gives-you-a-pat-on-the-head = { CAPITALIZE(CASE($a1, "nom")) } гладит вас по голове, чтобы поднять ваше настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
looks-visibly-upset-as-you-pat-on = { CAPITALIZE(CASE($a1, "nom")) } выглядит заметно расстроенно, когда вы гладите { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } по голове.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
pulls-on-s-tail = { CAPITALIZE(CASE($a1, "nom")) } дергает за хвост { CASE($a2, "gen") }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-pull-on-s-tail = Вы дергаете за хвост { CASE($a1, "gen") }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
pulls-on-your-tail = { CAPITALIZE(CASE($a1, "nom")) } дергает вас за хвост!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
makes-a-grumbling-noise-as-you-pull = { CAPITALIZE(CASE($a1, "nom")) } издает ворчащий звук, когда вы дергаете за { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } хвост!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
pulls-on-s-tail-and-it-rips = { CAPITALIZE(CASE($a1, "nom")) } дергает за хвост { CASE($a2, "gen") }... и хвост отрывается!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-hear-a-ripping-sound = Вы слышите звук разрыва.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-pull-on-s-tail-and-it = Вы дергаете за хвост { CASE($a1, "gen") }... и хвост отрывается!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
pulls-on-your-tail-and-it-rips = { CAPITALIZE(CASE($a1, "nom")) } дергает вас за хвост... и хвост отрывается!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
embraces-in-a-tight-bear-hug = { CAPITALIZE(CASE($a1, "nom")) } заключает { CASE($a2, "acc") } в крепких медвежьих объятиях!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-wrap-into-a-tight-bear-hug = Вы заключаете { CASE($a1, "acc") } в крепких медвежьих объятиях!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
squeezes-you-super-tightly-in-a-firm = { CAPITALIZE(CASE($a1, "nom")) } заключает вас в крепких медвежьих объятиях!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
hugs-to-make-feel-better = { CAPITALIZE(CASE($a1, "nom")) } обнимает { CASE($a2, "acc") }, чтобы поднять { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-hug-to-make-feel-better = Вы обнимаете { CASE($a1, "acc") }, чтобы поднять { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
hugs-you-to-make-you-feel-better = { CAPITALIZE(CASE($a1, "nom")) } обнимает вас, чтобы поднять ваше настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
it-feels-like-is-over-heating-as = Кажется, что { $a1 } в состоянии перегрева, когда { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } обнимает вас.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
it-feels-like-is-freezing-as-hug = Кажется, что { $a1 } в состоянии переохлаждения, когда { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } обнимает вас.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
it-feels-like-is-over-heating-as-2 = Кажется, что { $a1 } в состоянии перегрева, когда вы обнимаете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
it-feels-like-is-freezing-as-you = Кажется, что { $a1 } в состоянии переохлаждения, когда вы обнимаете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
looks-visibly-upset-as-you-hug = { CAPITALIZE(CASE($a1, "nom")) } выглядит заметно расстроенно, когда вы обнимаете { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    }.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
examines-self = { CAPITALIZE(CASE($a1, "nom")) } осматривает себя.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-check-yourself-for-shrapnel = Вы проверяете себя на наличие осколков.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
stuck-to = застревает у вас на
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
embedded-in = впивается у вас в
# machine draft
there-is-your = {"\u0009"} <a href='byond://?src={ $a1 };embedded_object={ $a2 };embedded_limb={ $a3 }'> У вас в теле торчит { $a4 } { $a5 }! Место: { CASE($a7, "nom") }.</a>
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-cant-grasp-your-with-itself = Вы не можете прижать вашу { CASE($a1, "acc") } ею же!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
trying-to-stop-the-bleeding = , пытаясь остановить кровотечение
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-try-grasping-at-your = Вы пытаетесь прижать { CASE($a1, "acc") }{ $a2 }...
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-fail-to-grasp-your = У вас не получается прижать { CASE($a1, "acc") }.
# machine draft
you-stop-holding-onto-your = { $a1 ->
        [self] Вы перестаёте держаться за себя.
       *[other] Вы отпускаете часть тела:{ $a1 }.
    }
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
self = себя
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
grasps-at = { CAPITALIZE(CASE($a1, "nom")) } прижимает { CASE($a3, "acc") } у себя{ $a4 }.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-grab-hold-of-your-tightly = Вы крепко прижимаете { CASE($a1, "acc") }.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-eyes-sting-a-little = Ваши глаза немного щиплет.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-eyes-burn = Ваши глаза горят.
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-eyes-itch-and-burn-severely = Ваши глаза сильно зудят и горят!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-eyes-start-to-burn-badly = Ваши глаза начинают сильно гореть!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-cant-see-anything = Вы ничего не видите!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-eyes-are-really-starting-to-hurt = Ваши глаза начинают сильно болеть. Это не хорошо!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
something-bright-flashes-in-the-corner-o = Что-то яркое вспыхивает в углу вашего зрения!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-armor-shields-you-from = Ваша броня поглощает воздействие от { $a1 }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
your-augmented-body-protects-you-from = Ваше аугментированное тело защищает вас от: { $a1 }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
something-has-changed-about-you = в вас что-то изменилось
