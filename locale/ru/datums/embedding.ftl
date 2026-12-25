# BandaStation: code/datums/embedding.dm
looks-sticky-and-could-probably-get-stuc = Этот предмет, вероятно, прилипнет к кому-нибудь, если его правильно бросить!
# BandaStation: code/datums/embedding.dm
has-a-fine-point-and-could-probably = У { CASE($a1, "gen") } тонкое остриё, и вероятно, может вонзиться в кого-нибудь, если правильно бросить!
# machine draft
bounces-off-s-armor-unable-to-embed = { CAPITALIZE(CASE($a1, "nom")) } отскакивает от брони { CASE($a2, "gen") }, не в силах застрять!
# machine draft
bounces-off-your-armor-unable-to-embed = { CAPITALIZE(CASE($a1, "nom")) } отскакивает от вашей брони, не в силах застрять!
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { CASE($a4, "acc") } { CASE($a3, "gen") }!
# machine draft
sticks-itself-to = прилипает к
# machine draft
embeds-itself-in = вонзается в
# machine draft
your = { CAPITALIZE(CASE($a1, "nom")) } вам { $a2 } { CASE($a3, "acc") }!
# machine draft
your-armor-has-protected-your = Ваша броня защитила вам { CASE($a1, "acc") }.
# machine draft
your-armor-has-softened-a-hit-to = Ваша броня смягчила удар по { CASE($a1, "dat") }.
# machine draft
attempts-to-remove-from-s = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") } с { CASE($a4, "gen") } { CASE($a3, "gen") }!
# machine draft
attempt-to-remove-from-your = { CAPITALIZE(CASE($a1, "nom")) } пытается снять { CASE($a2, "acc") } с { CASE($a3, "gen") } у вас!
# machine draft
you-attempt-to-remove-from-s = Вы пытаетесь извлечь { CASE($a1, "acc") } из { CASE($a3, "gen") } { CASE($a2, "gen") }...
# machine draft
attempts-to-remove-from = { CAPITALIZE(CASE($a1, "nom")) } пытается извлечь { CASE($a2, "acc") } у себя из { CASE($a4, "gen") }.
# machine draft
you-attempt-to-remove-from-your = Вы пытаетесь извлечь { CASE($a1, "acc") } из { CASE($a2, "gen") }...
# machine draft
successfully-rips-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывает { CASE($a2, "acc") } у себя из { CASE($a5, "gen") }!
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# BandaStation: code/modules/language/beachbum.dm
out = вне
# machine draft
you-successfully-remove-from-your = Вы успешно извлекаете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
successfully-rips-of-s = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывает { CASE($a2, "acc") } из { CASE($a5, "gen") } { CASE($a4, "gen") }!
# machine draft
removes-from-your = { CAPITALIZE(CASE($a1, "nom")) } извлекает { CASE($a2, "acc") } у вас из { CASE($a3, "gen") }!
# machine draft
you-successfully-remove-from-s = Вы успешно извлекаете { CASE($a1, "acc") } из { CASE($a3, "gen") } { CASE($a2, "gen") }.
# machine draft
something-in-your-jostles-and-stings = Что-то в { CASE($a1, "pre") } шевелится и жалит вас!
# machine draft
embedded-in-your-jostles-and-stings = { CAPITALIZE(CASE($a1, "nom")) } в { CASE($a2, "pre") } шевелится и жалит!
# machine draft
something-in-your = Что-то в { CASE($a1, "pre") } { $a2 }
# machine draft
hurts = больно!
# machine draft
weighs-you-down = тянет вас вниз.
# machine draft
embedded-in-your = { CAPITALIZE(CASE($a1, "nom")) } застрял{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] и
       *[other] {""}
    } у вас в { CASE($a2, "pre") }, и это { $a3 }
# machine draft
begins-plucking-from-with = { CAPITALIZE(CASE($a1, "nom")) } начинает вытаскивать { CASE($a2, "acc") } у себя из { CASE($a4, "gen") } с помощью { CASE($a5, "gen") }...
# machine draft
you-start-plucking-from-your-with = Вы начинаете вытаскивать { CASE($a1, "acc") } у себя из { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }...
# machine draft
begins-plucking-from-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает вытаскивать { CASE($a2, "acc") } из { CASE($a4, "gen") } { CASE($a3, "gen") } с помощью { CASE($a5, "gen") }...
# machine draft
you-start-plucking-from-s-with = Вы начинаете вытаскивать { CASE($a1, "acc") } из { CASE($a3, "gen") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
begins-plucking-from-your-with = { CAPITALIZE(CASE($a1, "nom")) } начинает вытаскивать { CASE($a2, "acc") } у вас из { CASE($a3, "gen") } с помощью { CASE($a4, "gen") }...{" "}
# machine draft
you-fail-to-pluck-from-your = Вам не удаётся выдернуть { CASE($a1, "acc") } у себя из { CASE($a2, "gen") }.
# machine draft
you-fail-to-pluck-from-s = Вам не удаётся выдернуть { CASE($a1, "acc") } из { CASE($a3, "gen") } { CASE($a2, "gen") }.
# machine draft
fails-to-pluck-from-your = { CAPITALIZE(CASE($a1, "dat")) } не удаётся выдернуть { CASE($a2, "acc") } у вас из { CASE($a3, "gen") }.
# machine draft
you-pluck-from-your = Вы выдёргиваете { CASE($a1, "acc") } у себя из { CASE($a2, "gen") }{ $a3 }
# machine draft
but-it-hurts-like-hell = , но это чертовски больно
# machine draft
falls-off-of-s = { CAPITALIZE(CASE($a1, "nom")) } падает с { CASE($a2, "gen") } { CASE($a3, "gen") }!
# machine draft
falls-off-of-your = { CAPITALIZE(CASE($a1, "nom")) } падает у вас с { CASE($a2, "gen") }!
# machine draft
falls-out-of-s = { CAPITALIZE(CASE($a1, "nom")) } выпадает из { CASE($a3, "gen") } { CASE($a2, "gen") }!
# machine draft
falls-out-of-your = { CAPITALIZE(CASE($a1, "nom")) } выпадает у вас из { CASE($a2, "gen") }!
# machine draft
that-was-embedded-in-your-disappears = { CAPITALIZE(CASE($a1, "nom")) }, застрявш{ GENDER($a1) ->
        [female] ая
        [neuter] её
        [plural] ие
       *[male] ий
    } в { CASE($a2, "pre") }, исчезает!
# machine draft
vanishes-from-s = { CAPITALIZE(CASE($a1, "nom")) } исчезает из { CASE($a3, "gen") } { CASE($a2, "gen") }!
# machine draft
vanishes-from = { CAPITALIZE(CASE($a1, "nom")) } исчезает из { CASE($a2, "gen") }!
# machine draft
is-violently-torn-from-s = { CAPITALIZE(CASE($a1, "nom")) } яростно вырван{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } из { CASE($a3, "gen") } { CASE($a2, "gen") }!
# machine draft
is-violently-torn-from-your = { CAPITALIZE(CASE($a1, "nom")) } яростно вырван{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } у вас из { CASE($a2, "gen") }!
# machine draft
is-sent-flying-towards-as-the-tears = { CAPITALIZE(CASE($a1, "nom")) } отлетает в сторону { CASE($a2, "gen") }, пока { CAPITALIZE(CASE($a3, "nom")) } вырывается из него!
# machine draft
you-are-launched-at-as-the-tears = Вас швыряет в сторону { CASE($a1, "gen") }: { CASE($a2, "nom") } вырывается из вашего тела и летит прямо в руку!
# machine draft
sticky = липкое
# machine draft
embeddable = можно вонзить
