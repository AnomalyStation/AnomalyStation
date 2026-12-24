# machine draft
text = <i>{ $a1 }</i>
# machine draft
a = Это { $a4 }{ $a5 }. Свойства: { $a3 }.
# BandaStation: code/game/atom/atom_examine.dm
a-2 = Это { $a3 }{ $a4 }.
# BandaStation: code/game/atom/atom_examine.dm
it-contains-units-of-various-reagents = Имеется <b>{ $a1 }</b> юнитов различных химикатов{ $a2 }
# BandaStation: code/game/atom/atom_examine.dm
units-of = &bull; { $a1 } юнитов { CAPITALIZE(CASE($a2, "gen")) }
# BandaStation: code/game/atom/atom_examine.dm
it-is-currently-reacting = Оно сейчас вступает в реакцию!
# BandaStation: code/game/atom/atom_examine.dm
the-solutions-ph-is-and-has-a = pH раствора равен { $a1 } и имеет температуру в { $a2 }K.
# BandaStation: code/game/atom/atom_examine.dm
it-contains-nothing = Внутри:<br>Ничего.
# BandaStation: code/game/atom/atom_examine.dm
it-has-unit-left = Имеется { $a1 } юнитов.
# BandaStation: code/game/atom/atom_examine.dm
its-empty = Пусто.
# machine draft
you-cant-get-a-whiff-of-with = Вы не можете вдохнуть запах { CASE($a1, "gen") } с закрытым лицом.
# machine draft
you-catch-a-whiff-of-it-smells = До вас доносится запах { CASE($a1, "gen") }. Пахнет как { CASE($a2, "nom") }.
# machine draft
abstract = абстрактный
# machine draft
this-is-an-abstract-concept-you-should = Это абстрактное понятие, сообщите об этом странной сущности по имени GITHUB!
# machine draft
indestructible = неразрушимо
# machine draft
lava-proof = лавоустойчивый
# machine draft
it-is-made-of-an-extremely-heat = Он сделан из чрезвычайно жаропрочного материала, вероятно, он выдержит даже лаву!
# machine draft
acid-proof = кислотоупорный
# machine draft
it-looks-pretty-robust-itd-probably-be = Выглядит довольно крепко! Вероятно, он выдержит кислоту!
# machine draft
freeze-proof = морозоустойчивый
# machine draft
it-is-made-of-cold-resistant-materials = Изготовлен из холодостойких материалов.
# machine draft
fire-proof = огнеупорный
# machine draft
it-is-made-of-fire-retardant-materials = Изготовлен из огнестойких материалов.
# machine draft
crush-proof = устойчивый к раздавливанию
# machine draft
bomb-proof = взрывоустойчивый
# machine draft
it-looks-like-it-could-survive-an = Похоже, это легко переживёт взрыв!
# machine draft
flammable = горючий
# machine draft
it-looks-like-it-could-easily-catch = Похоже, это легко загорится.
# BandaStation: code/game/atom/atom_examine.dm
holographic = голографический
# BandaStation: code/game/atom/atom_examine.dm
it-looks-like-a-hologram = Похоже на голограмму.
# BandaStation: code/game/atom/atom_examine.dm
object = объект
# BandaStation: code/game/atom/atom_examine.dm
it-is-made-out-of = Объект сделан из { CASE($a1, "gen") }.
# machine draft
made-of = (материалы: { $a1 })
# machine draft
text-3 = { $a1 }: { $a2 }
# machine draft
is = { CAPITALIZE(CASE($a1, "nom")) } - { $a2 }.
# machine draft
text-4 = <em>{ $a1 }</em>
# machine draft
text-5 = { $a1 }
# machine draft
text-6 = { $a1 }{ $a2 }<em>{ $a3 }</em>
# machine draft
text-7 = { $a1 }{" "}
# machine draft
it-is-extremely-robust-itll-probably-wit = Это чрезвычайно прочная вещь! Она наверняка выдержит всё, что с ней может случиться!
# machine draft
it-is-extremely-solid-it-should-be = Это чрезвычайно крепкая вещь. Она должна выдержать даже наезд шаттла!
# machine draft
thats = Это
# machine draft
this-is = Это
# machine draft
text-8 = { $a2 }
# machine draft
text-2 = {" "}{ WORD($a1) }
# machine draft
before-name = { CASE($a2, "nom") } { WORD($a1) }
    .gen = { CASE($a2, "gen") } { WORD($a1) }
    .dat = { CASE($a2, "dat") } { WORD($a1) }
    .acc = { CASE($a2, "acc") } { WORD($a1) }
    .ins = { CASE($a2, "ins") } { WORD($a1) }
    .pre = { CASE($a2, "pre") } { WORD($a1) }
    .gender = { GENDER($a2) }
