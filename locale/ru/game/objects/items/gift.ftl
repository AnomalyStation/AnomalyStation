# machine draft
peeks-inside-and-cries-self-to-death = { CAPITALIZE(CASE($a1, "nom")) } заглядывает в { CASE($a2, "acc") } и доводит себя плачем до смерти! Похоже, { WORD($a4) } в списке непослушных...
# machine draft
it-contains = Содержит { CASE($a1, "acc") }.
# machine draft
youre-supposed-to-be-spreading-gifts-not = Вы должны раздавать подарки, а не открывать их сами!
# machine draft
oh-no-the-present-that-opened-had = О нет! В подарке, который открыл { CAPITALIZE(CASE($a1, "nom")) }, ничего не оказалось!
# machine draft
unwraps-finding-inside = { CAPITALIZE(CASE($a1, "nom")) } разворачивает { CASE($a2, "acc") } и находит внутри { CASE($a3, "acc") }!
# machine draft
for = { $a1 } для { CASE($a2, "gen") } ({ WORD($a3) })
    .gen = { CASE($a1, "gen") } для { CASE($a2, "gen") } ({ WORD($a3) })
    .dat = { CASE($a1, "dat") } для { CASE($a2, "gen") } ({ WORD($a3) })
    .acc = { CASE($a1, "acc") } для { CASE($a2, "gen") } ({ WORD($a3) })
    .ins = { CASE($a1, "ins") } для { CASE($a2, "gen") } ({ WORD($a3) })
    .pre = { CASE($a1, "pre") } для { CASE($a2, "gen") } ({ WORD($a3) })
    .gender = { GENDER($a1) }
# machine draft
this-gift-isnt-for-you-and-you = Этот подарок не для вас, и вы не хотите попасть к Санте в чёрный список!
# machine draft
gift = подарок
    .gen = подарка
    .dat = подарку
    .acc = подарок
    .ins = подарком
    .pre = подарке
    .gender = male
# machine draft
presents-eek = ПОДАРКИ!!!! и-и-и!
