# machine draft
is-empty = { CAPITALIZE(CASE($a1, "nom")) } пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# BandaStation: code/modules/antagonists/heretic/items/eldritch_flask.dm
is-full = { CAPITALIZE(CASE($a1, "nom")) } полон.
# machine draft
you-fill-with-units-of-the-contents = Вы наполняете { CASE($a1, "acc") } { $a2 } ед. содержимого { CASE($a3, "gen") }.
# machine draft
not-enough-left = Осталось слишком мало!
# machine draft
you-switch-the-nozzle-setting-to = Вы переключаете настройку сопла на { CASE($a1, "acc") }.
# machine draft
are-you-sure-you-want-to-empty = Вы уверены, что хотите это опустошить?
# machine draft
empty-bottle = Пустая бутылка:
# machine draft
you-empty-onto-the-floor = Вы высыпаете { CASE($a1, "acc") } на пол.
# machine draft
as-you-open-a-mist-spritzes-out = Когда вы открываете { CASE($a1, "acc") }, изнутри вырывается облачко пара!
# machine draft
is-putting-the-nozzle-of-in-mouth = { CAPITALIZE(CASE($a1, "nom")) } вставляет сопло { CASE($a2, "gen") } в { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } рот! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пыта{ GENDER($a4) ->
       *[male] ется
        [female] ется
        [neuter] ется
        [plural] ются
    } покончить с собой!
# BandaStation: code/modules/projectiles/gun.dm
pulls-the-trigger = { CAPITALIZE(CASE($a1, "nom")) } спускает курок!
# machine draft
pulls-the-trigger-but-is-empty = { CAPITALIZE(CASE($a1, "nom")) } нажимает на спусковой крючок... но { CAPITALIZE(CASE($a2, "nom")) } пуст!
# machine draft
decided-life-was-worth-living = { CAPITALIZE(CASE($a1, "nom")) } решил, что жизнь стоит того, чтобы жить.
# machine draft
begins-huffing-it-looks-like-getting-a = { CAPITALIZE(CASE($a1, "nom")) } начинает вдыхать { CASE($a2, "acc") }! Похоже, { $a3 } ловит грязный кайф!
# machine draft
you-can-not-empty-this = Это нельзя опустошить!
