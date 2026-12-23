# machine draft
peeks-inside-and-cries-self-to-death = { CAPITALIZE(CASE($a1, "nom")) } заглядывает в { CASE($a2, "acc") } и доводит { GENDER($a3) ->
       *[male] себя
        [female] себя
        [neuter] себя
        [plural] себя
    } до смерти плачем! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } оказал{ GENDER($a5) ->
       *[male] ся
        [female] ась
        [neuter] ось
        [plural] ись
    } в списке непослушных...
# machine draft
it-contains = Содержит { CASE($a1, "acc") }.
# machine draft
youre-supposed-to-be-spreading-gifts-not = Вы должны раздавать подарки, а не открывать их сами!
# machine draft
oh-no-the-present-that-opened-had = О нет! В подарке, который открыл { CAPITALIZE(CASE($a1, "nom")) }, ничего не оказалось!
# machine draft
unwraps-finding-inside = { CAPITALIZE(CASE($a1, "nom")) } разворачивает { CASE($a2, "acc") } и находит внутри { CASE($a3, "acc") }!
# machine draft
for = { $a1 } за { $a2 } ({ $a3 })
# machine draft
this-gift-isnt-for-you-and-you = Этот подарок не для вас, и вы не хотите попасть к Санте в чёрный список!
