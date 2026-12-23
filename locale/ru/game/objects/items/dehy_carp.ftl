# machine draft
you-pet-you-swear-it-looks-up = Вы гладите { CASE($a1, "acc") }. Кажется, { GENDER($a1) ->
       *[male] он смотрит
        [female] она смотрит
        [neuter] оно смотрит
        [plural] они смотрят
    } на вас снизу вверх.
# machine draft
its-growing = Он растёт!
# machine draft
swells-up = { CAPITALIZE(CASE($a1, "nom")) } раздувается!
# machine draft
starts-eating-it-looks-like-trying-to = { CAPITALIZE(CASE($a1, "nom")) } начинает есть { CASE($a2, "acc") }. Похоже, { $a3 } пытается покончить с собой!
# machine draft
the-newly-grown-looks-up-at-you = Недавно выросший { CAPITALIZE(CASE($a1, "nom")) } смотрит на вас дружелюбными глазами.
# machine draft
you-have-a-bad-feeling-about-this = У вас дурное предчувствие.
