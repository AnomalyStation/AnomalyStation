# machine draft
lenses-set-to = линзы установлены на { CASE($a1, "acc") }
# machine draft
its-set-to-mode = Режим: { $a1 }.
# machine draft
rams-into-chest-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } вонзает { CASE($a2, "acc") } в грудь { CASE($a3, "gen") }! Похоже, { $a4 } пытается покончить с собой!
# machine draft
equip-the-processor-in-one-of-your = Экипируйте процессор в один из активных модулей, чтобы получить доступ к загруженным продвинутым операциям.
# machine draft
advanced-surgeries-available = Доступные продвинутые операции:
# machine draft
copying-designs = копирование чертежей...
# machine draft
bone-cutting-mode = Режим резки кости { CASE($a1, "gen") }
# machine draft
gears-set-to = передачи на { CASE($a1, "acc") }
# machine draft
it-resembles-a = Похоже на { CASE($a1, "acc") }.
# machine draft
the-patients-limbs-look-too-sturdy-to = Конечности пациента выглядят слишком крепкими для ампутации.
# machine draft
does-not-have-a-tail = У { CASE($a1, "gen") } нет хвоста.
# machine draft
is-already-missing-that-limb-what-more = У { CASE($a1, "gen") } уже нет этой конечности, чего ещё вы хотите?
# machine draft
begins-to-secure-around-s = { CAPITALIZE(CASE($a1, "nom")) } начинает закреплять { CASE($a2, "acc") } вокруг { CASE($a4, "gen") } { CASE($a3, "gen") }.
# machine draft
begins-to-secure-around-your = { CAPITALIZE(CASE($a1, "nom")) } начинает закреплять { CASE($a2, "acc") } вокруг { CASE($a3, "gen") } у вас!
# machine draft
violently-slams-shut-amputating-s = { CAPITALIZE(CASE($a1, "nom")) } с силой захлопывается, ампутируя { CASE($a3, "acc") } { CASE($a2, "gen") }.
# machine draft
you-amputate-s-with = Вы ампутируете { CASE($a2, "acc") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
select-reagent-to-filter = Выберите реагент для фильтра
# machine draft
whitelist-reagent = Реагент в белый список
# machine draft
touches-the-end-of-to-igniting-it = { CAPITALIZE(CASE($a1, "nom")) } подносит кончик { CASE($a2, "gen") } к { CASE($a3, "dat") } и поджигает с облачком дыма.
# machine draft
is-slitting-with-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } режет себе { CASE($a3, "acc") } с помощью { CASE($a4, "gen") }! Похоже, { GENDER($a1) ->
        [female] она пытается
        [neuter] оно пытается
        [plural] они пытаются
       *[male] он пытается
    } покончить с собой!
# machine draft
is-pinching-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } пережимает себя { CASE($a3, "ins") }! Похоже, { GENDER($a1) ->
        [female] она пытается
        [neuter] оно пытается
        [plural] они пытаются
       *[male] он пытается
    } покончить с собой!
