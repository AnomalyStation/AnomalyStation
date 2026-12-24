# machine draft
is-cursed-with-the-curse-of-hunger = { CAPITALIZE(CASE($a1, "nom")) } проклят{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } проклятием голода!
# machine draft
is-cursed-with-the-curse-of-polymorph = { CAPITALIZE(CASE($a1, "nom")) } проклят{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } проклятием полиморфа!
# machine draft
of = { CASE($a1, "nom") } { CASE($a2, "gen") }
    .gen = { CASE($a1, "gen") } { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } { CASE($a2, "gen") }
    .acc = { CASE($a1, "acc") } { CASE($a2, "gen") }
    .ins = { CASE($a1, "ins") } { CASE($a2, "gen") }
    .pre = { CASE($a1, "pre") } { CASE($a2, "gen") }
    .gender = { GENDER($a1) }
# machine draft
of-slaying = { CASE($a1, "nom") } истребления { CASE($a2, "gen") }
    .gen = { CASE($a1, "gen") } истребления { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } истребления { CASE($a2, "gen") }
    .acc = { CASE($a1, "acc") } истребления { CASE($a2, "gen") }
    .ins = { CASE($a1, "ins") } истребления { CASE($a2, "gen") }
    .pre = { CASE($a1, "pre") } истребления { CASE($a2, "gen") }
    .gender = { GENDER($a1) }
# machine draft
of-summoning = { CASE($a1, "nom") } призыва { CASE($a2, "gen") }
    .gen = { CASE($a1, "gen") } призыва { CASE($a2, "gen") }
    .dat = { CASE($a1, "dat") } призыва { CASE($a2, "gen") }
    .acc = { CASE($a1, "acc") } призыва { CASE($a2, "gen") }
    .ins = { CASE($a1, "ins") } призыва { CASE($a2, "gen") }
    .pre = { CASE($a1, "pre") } призыва { CASE($a2, "gen") }
    .gender = { GENDER($a1) }
# machine draft
of-shrapnel = { CASE($a1, "nom") } со шрапнелью ({ $a2 })
    .gen = { CASE($a1, "gen") } со шрапнелью ({ $a2 })
    .dat = { CASE($a1, "dat") } со шрапнелью ({ $a2 })
    .acc = { CASE($a1, "acc") } со шрапнелью ({ $a2 })
    .ins = { CASE($a1, "ins") } со шрапнелью ({ $a2 })
    .pre = { CASE($a1, "pre") } со шрапнелью ({ $a2 })
    .gender = { GENDER($a1) }
# machine draft
of-strength = { CASE($a1, "nom") } силы
    .gen = { CASE($a1, "gen") } силы
    .dat = { CASE($a1, "dat") } силы
    .acc = { CASE($a1, "acc") } силы
    .ins = { CASE($a1, "ins") } силы
    .pre = { CASE($a1, "pre") } силы
    .gender = { GENDER($a1) }
# machine draft
of-the-fool = { CASE($a1, "nom") } дурака
    .gen = { CASE($a1, "gen") } дурака
    .dat = { CASE($a1, "dat") } дурака
    .acc = { CASE($a1, "acc") } дурака
    .ins = { CASE($a1, "ins") } дурака
    .pre = { CASE($a1, "pre") } дурака
    .gender = { GENDER($a1) }
# machine draft
eternally-hungry = , вечного голода
# machine draft
of-the-glutton = {" "}обжоры
# machine draft
cursed-with-hunger = {" "}с проклятием голода
# machine draft
consumer-of-all = , пожиратель всего
# machine draft
of-the-feast = {" "}пиршества
# machine draft
transforming = , с даром превращения
# machine draft
of-the-polymorph = {" "}полиморфа
# machine draft
cursed-with-polymorphing = {" "}с проклятием полиморфа
# machine draft
changer-of-all = , изменитель всего
# machine draft
of-changing = {" "}перемен
# machine draft
of-speed = { CASE($a1, "nom") } скорости
    .gen = { CASE($a1, "gen") } скорости
    .dat = { CASE($a1, "dat") } скорости
    .acc = { CASE($a1, "acc") } скорости
    .ins = { CASE($a1, "ins") } скорости
    .pre = { CASE($a1, "pre") } скорости
    .gender = { GENDER($a1) }
# machine draft
of-the-windseeker = { CASE($a1, "nom") } Искателя ветра
    .gen = { CASE($a1, "gen") } Искателя ветра
    .dat = { CASE($a1, "dat") } Искателя ветра
    .acc = { CASE($a1, "acc") } Искателя ветра
    .ins = { CASE($a1, "ins") } Искателя ветра
    .pre = { CASE($a1, "pre") } Искателя ветра
    .gender = { GENDER($a1) }
# machine draft
text = { WORD($a1) }{ WORD($a2) }
