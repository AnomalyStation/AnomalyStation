# machine draft
s = { CASE($a1, "gen") } { $a2 } { $a3 }!
# machine draft
text = <b>{ $a1 }</b>
# machine draft
your = Ваш { $a1 } { $a2 }!
# BandaStation: code/datums/wounds/_wounds.dm
youre-already-interacting-with = Вы уже взаимодействуете с { CASE($a1, "ins") }!
# machine draft
text-2 = { $a1 }{ $a2 }
# BandaStation: code/datums/wounds/_wounds.dm
there-is-a-holo-image-next-to = <br>Рядом с раной есть голо-изображение, указывающее на возможные варианты лечения.
# machine draft
is-fastened-in-a-sling-of = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } { $a3 }закреплён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в петле из { CASE($a4, "gen") }
# machine draft
text-3 = { $a1 } { $a2 } { $a3 }
# machine draft
its-suffering = Страдает от { $a1 } { $a2 }.
# machine draft
its-suffering-2 = Страдает от { $a1 } { $a2 }!
# machine draft
its-suffering-3 = Страдает от { $a1 } { $a2 }!!
# BandaStation: code/datums/wounds/_wounds.dm
just-barely = едва
# BandaStation: code/datums/wounds/_wounds.dm
loosely = свободно
# BandaStation: code/datums/wounds/_wounds.dm
mostly = преимущественно
# BandaStation: code/datums/wounds/_wounds.dm
tightly = плотно
# machine draft
text-4 = { $a1 }!
# machine draft
text-5 = { $a1 }.
# machine draft
detected-risk-description = Обнаружен { $a1 }!<br>Риск: { $a2 }<br>Описание: { $a3 }<br>
# BandaStation: code/datums/wounds/_wounds.dm
treatment-guide = <i>Руководство по лечению: { $a1 }</i><br>
# BandaStation: code/datums/wounds/_wounds.dm
homemade-remedies = <i>Домашнее средство: { $a1 }</i>
# BandaStation: code/datums/wounds/_wounds.dm
trivial = Тривиальная
# BandaStation: code/datums/wounds/_wounds.dm
moderate = Умеренная
# BandaStation: code/datums/wounds/_wounds.dm
severe = <b>Тяжелая</b>
# BandaStation: code/datums/wounds/_wounds.dm
critical = <b>Критическая</b>
# machine draft
type-severity-description-recommended-tr = Тип: { $a1 }<br>Тяжесть: { $a2 }<br>Описание: { $a3 }<br>Рекомендуемое лечение: { $a4 }
