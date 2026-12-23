# machine draft
the-were = { $a1 } были:
# machine draft
escape-from-captivity = Сбежать из плена.
# machine draft
survive-and-advance-the-hive = Выживайте и развивайте Улей.
# machine draft
the-were-2 = { CAPITALIZE(CASE($a1, "nom")) } — это: <br>
# machine draft
while-trying-to-escape-captivity = { CAPITALIZE($a1) } при попытке сбежать из плена!
# machine draft
in-captivity = { CAPITALIZE($a1) } в плену!
# machine draft
and-managed-to = { CAPITALIZE(CASE($a1, "nom")) } и сумел{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { $a2 }
# machine draft
escape-captivity = вырвитесь из плена!
# machine draft
overall-xenomorphs-remained-alive-and-in = <br> <span class='neutraltext big'> В целом { $a1 } ксеноморфов остались живы в плену, а { $a2 } удалось сбежать!</span> <br>
# machine draft
xenobiological-containment-architecture = ксенобиологическая конструкция содержания
# machine draft
xenofauna-combat-effectiveness = боевая эффективность против ксенофауны
# machine draft
nanotrasen-thanks-the-crew-of-for-provid = <span class='neutraltext'>Нанотрейзен благодарит экипаж { CASE($a1, "gen") } за предоставление крайне необходимых данных исследований по теме: <b>{ $a2 }</b>.</span>
# machine draft
the-progenitor-of-this-hive-was-as = Прародитель этого улья — { $a1 } в роли { $a2 }: успешный побег из плена!
# machine draft
the-progenitor-of-this-hive-was-as-2 = Прародитель этого улья — { $a1 } в роли { $a2 }: сбежать из плена не удалось
