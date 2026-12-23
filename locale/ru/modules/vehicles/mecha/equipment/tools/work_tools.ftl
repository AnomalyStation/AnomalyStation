# machine draft
no-further-supplies-can-be-provided-to = Больше припасов для { CASE($a1, "gen") } предоставить нельзя.
# machine draft
no-providable-supplies-found-in-cargo-ho = В грузовом отсеке не найдено доступных припасов
# machine draft
is-firmly-secured = { CAPITALIZE(CASE($a1, "nom")) } надёжно закреплен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
not-enough-room-in-cargo-compartment = В грузовом отсеке недостаточно места!
# machine draft
lifts-and-starts-to-load-it-into = { CAPITALIZE(CASE($a1, "nom")) } поднимает { CASE($a2, "acc") } и начинает грузить { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } в грузовой отсек.
# machine draft
successfully-loaded = { CAPITALIZE(CASE($a1, "nom")) } успешно загружен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
tosses-like-a-piece-of-paper = { CAPITALIZE(CASE($a1, "nom")) } швыряет { CASE($a2, "acc") }, как лист бумаги!
# machine draft
tosses-you-like-a-piece-of-paper = { CAPITALIZE(CASE($a1, "nom")) } швыряет вас, как лист бумаги!
# BandaStation: code/modules/clothing/clothing.dm
you-push-out-of-the-way = Вы убираете { $a1 }.
# machine draft
pushes-out-of-the-way = { CAPITALIZE(CASE($a1, "nom")) } отталкивает { CASE($a2, "acc") } с дороги.
# machine draft
pushes-you-aside = { CAPITALIZE(CASE($a1, "nom")) } отодвигает вас в сторону.
# machine draft
rips-s-arms-off = { CAPITALIZE(CASE($a1, "nom")) } отрывает руки { CASE($a2, "dat") }!
# machine draft
rips-your-arms-off = { CAPITALIZE(CASE($a1, "nom")) } отрывает вам руки!
# machine draft
squeezes = { CAPITALIZE(CASE($a1, "nom")) } сжимает { CASE($a2, "acc") }!
# machine draft
squeezes-you = { CAPITALIZE(CASE($a1, "nom")) } сжимает вас!
# machine draft
you-hear-something-crack = Вы слышите, как что-то трескается.
# machine draft
refill-failed-no-compatible-tank-found = Заправка не удалась. Подходящий бак не найден.
# machine draft
refill-failed-source-tank-empty = Пополнение не удалось. Исходный бак пуст.
# BandaStation: code/game/machinery/computer/records/records.dm
out-of-range = слишком далеко!
# machine draft
this-conversion-kit-can-only-be-applied = Этот набор для переделки можно применить только к моделям APLU MK-I.
# machine draft
panel-must-be-open-in-order-to = Панель { CASE($a1, "gen") } должна быть открыта, чтобы применить этот набор для переделки.
# machine draft
must-be-unoccupied-before-this-conversio = { CAPITALIZE(CASE($a1, "nom")) } должен быть свободен, прежде чем можно применить этот набор для переделки.
# machine draft
the-conversion-process-requires-a-cell-i = Для процесса преобразования требуется установленная батарея.
# machine draft
this-kit-cannot-be-applied-with-hardpoin = Этот набор нельзя применить, пока установлено навесное оборудование.
# machine draft
s-cargo-hold-must-be-empty-before = Прежде чем применить этот набор для переоборудования, нужно опустошить грузовой отсек { CASE($a1, "gen") }.
