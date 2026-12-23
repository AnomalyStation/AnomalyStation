# machine draft
begins-to-eat-it-looks-like-not = { CAPITALIZE(CASE($a1, "nom")) } начинает есть { CASE($a2, "acc") }! Похоже, { WORD($a3) } не блещ{ GENDER($a3) ->
        [plural] ут
       *[other] ет
    } умом!
# machine draft
shatters = { CAPITALIZE(CASE($a1, "nom")) } разбивается.
# machine draft
you-hear-a-small-glass-object-shatter = Вы слышите, как разбивается маленький стеклянный предмет.
# machine draft
the-contents-of-splash-onto-you-as = Содержимое { CASE($a1, "gen") } расплёскивается на вас, когда вы на { GENDER($a1) ->
       *[male] него
        [female] неё
        [neuter] него
        [plural] них
    } наступаете!
# machine draft
begins-to-stab-self-with-it-looks = { CAPITALIZE(CASE($a1, "nom")) } начинает колоть себя { CASE($a3, "ins") }! Похоже на попытку самоубийства!
# machine draft
you-feel-the-contents-of-splash-onto = Вы наступаете и чувствуете, как на вас выплёскивается содержимое { CASE($a1, "gen") }!
# machine draft
a-replacement = { GENDER($a1) ->
        [female] Запасная
        [neuter] Запасное
        [plural] Запасные
       *[male] Запасной
    } { $a1 }.
# machine draft
a-burnt-out = { GENDER($a1) ->
        [female] Перегоревшая
        [neuter] Перегоревшее
        [plural] Перегоревшие
       *[male] Перегоревший
    } { $a1 }.
# machine draft
a-broken = { GENDER($a1) ->
        [female] Разбитая
        [neuter] Разбитое
        [plural] Разбитые
       *[male] Разбитый
    } { $a1 }.
