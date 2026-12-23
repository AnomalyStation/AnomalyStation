# machine draft
a-holotags-been-attached-projecting = Прикреплена голометка, проецирующая "<b>{ $a1 }</b>".
# machine draft
it-looks-like-you-could-probably-scan = Похоже, вы, вероятно, можете отсканировать и пометить его с помощью <b>{ CASE($a1, "gen") }</b>.
# machine draft
already-has-a-holotag-attached = К { CASE($a1, "dat") } уже прикреплена голометка!
# machine draft
you-affix-a-holotag-to = Вы прикрепляете голобирку к { CASE($a1, "dat") }.
# machine draft
entering-the-link-would-be-a-very = Входить в эту ссылку было бы очень плохой идеей.
# machine draft
is-violently-pulled-into-the-link = { CAPITALIZE(CASE($a1, "acc")) } с силой втягивает в связь!
# machine draft
touching-the-portal-you-are-quickly-pull = Коснувшись портала, вы быстро втягиваетесь в мир невообразимого ужаса!
# machine draft
its-but-flesh-has-an-ashy-texture = Это { $a1 }, но { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } плоть имеет пепельную текстуру, а { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } лицо лишено черт, кроме жуткой улыбки.
# machine draft
reemerges-from-the-link = { CAPITALIZE(CASE($a1, "nom")) } возвращается из связи!
# machine draft
a-has-been-created-in = { CAPITALIZE(CASE($a1, "nom")) } создан в { CASE($a2, "pre") }!
# BandaStation: code/modules/antagonists/heretic/structures/mawed_crucible.dm
its-at-stability = Стабильность: <b>{ $a1 }%</b>.
