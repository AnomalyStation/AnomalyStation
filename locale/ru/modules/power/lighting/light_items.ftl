# machine draft
begins-to-eat-it-looks-like-not = { CAPITALIZE(CASE($a1, "nom")) } начинает есть { CASE($a2, "acc") }! Похоже, { CAPITALIZE(CASE($a3, "nom")) } не очень сообразителен!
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
