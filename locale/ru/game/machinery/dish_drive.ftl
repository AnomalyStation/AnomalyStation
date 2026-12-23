# BandaStation: code/modules/food_and_drinks/machinery/processor.dm
is-empty = Внутри { CASE($a1, "gen") } пусто!
# machine draft
text = { $a1 } { $a2 }
# machine draft
alt-click-it-to-beam-its-contents = Alt-клик, чтобы отправить содержимое лучом в ближайшие мусорные баки.
# machine draft
it-contains-is-at-the-top-of = Внутри: { $a1 }.{"\u000A"}Сверху стопки: { $a2 }.
# machine draft
drive-empty = привод пуст
# machine draft
taken = { CASE($a1, "nom") }: взято
# machine draft
placed-in-drive = { CASE($a1, "nom") }: помещено в привод
# machine draft
beams-up = { CAPITALIZE(CASE($a1, "nom")) } передаёт лучом { CASE($a2, "acc") }!
# machine draft
disposal-signal-sent = сигнал утилизации отправлен
# machine draft
buzzes-there-are-no-disposal-bins-in = { CAPITALIZE(CASE($a1, "nom")) } жужжит. Поблизости нет мусорных баков!
# machine draft
not-enough-energy-to-continue = Недостаточно энергии для продолжения!
# machine draft
and-beams-stored-item-into-the-nearby = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } и отправляет хранящиеся предметы ({ $a3 }) в ближайший приёмник: { $a4 }.
# machine draft
whooshes = свистит
# machine draft
bwooms = бухает
# machine draft
fwooms = фшухает
# machine draft
pshooms = пшумит
# machine draft
there-are-no-disposable-items-in = В { CASE($a1, "pre") } нет предметов для утилизации!
