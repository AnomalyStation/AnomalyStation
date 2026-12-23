# machine draft
lenses-set-to = линзы: режим { $a1 ->
        [drill] сверления
       *[mend] заживления
    }
# machine draft
its-set-to-mode = Выбран режим { $a1 ->
        [mending] заживления
        [drilling] сверления
        [scalpel] скальпеля
       *[saw] пилы
    }.
# machine draft
rams-into-chest-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } вонзает { CASE($a2, "acc") } себе в грудь! Похоже, { GENDER($a1) ->
        [female] она
        [neuter] оно
        [plural] они
       *[male] он
    } пыта{ GENDER($a1) ->
        [female] ется
        [neuter] ется
        [plural] ются
       *[male] ется
    } покончить с собой!
# machine draft
equip-the-processor-in-one-of-your = Экипируйте процессор в один из активных модулей, чтобы получить доступ к загруженным продвинутым операциям.
# machine draft
advanced-surgeries-available = Доступные продвинутые операции:
# machine draft
copying-designs = копирование чертежей...
# machine draft
bone-cutting-mode = режим резки кости { $a1 ->
        [enabled] включён
       *[disabled] выключен
    }
# machine draft
gears-set-to = шестерни: режим { $a1 ->
        [clamp] зажима
       *[retract] расширения
    }
# machine draft
it-resembles-a = Похоже на { $a1 ->
        [retractor] ретрактор
       *[hemostat] гемостат
    }.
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
is-slitting-with-it-looks-like-trying = { CAPITALIZE(CASE($a1, "nom")) } режет себе { $a3 ->
        [wrists] запястья
        [throat] горло
       *[stomach] живот
    } с помощью { CASE($a4, "gen") }! Похоже, { GENDER($a1) ->
        [female] она
        [neuter] оно
        [plural] они
       *[male] он
    } пыта{ GENDER($a1) ->
        [female] ется
        [neuter] ется
        [plural] ются
       *[male] ется
    } покончить с собой!
# machine draft
is-pinching-self-with-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } пережимает себя { CASE($a3, "ins") }! Похоже, { GENDER($a1) ->
        [female] она пытается
        [neuter] оно пытается
        [plural] они пытаются
       *[male] он пытается
    } покончить с собой!
