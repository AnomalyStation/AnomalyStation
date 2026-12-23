# machine draft
you-cant-insert-into-while-currently-act = Вы не можете вставить { CASE($a1, "acc") } в { CASE($a2, "acc") }, пока { GENDER($a2) ->
        [female] она работает
        [neuter] оно работает
        [plural] они работают
       *[male] он работает
    }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
there-is-already-a-core-in = Уже есть ядро в { CASE($a1, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
is-stuck-to-your-hand = { CAPITALIZE(CASE($a1, "nom")) } застревает в вашей руке.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
unfortunately-due-to-diminishing-supplie = К сожалению, из-за уменьшения запасов сжатой аномальной материи, { CASE($a1, "acc") } и любые ядра такого типа больше не имеют достаточного уровня качества для сжатия в рабочее ядро.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-insert-into = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
there-is-already-a-bomb-in = Уже есть бомба в { CASE($a1, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
is-incomplete = { CAPITALIZE(CASE($a1, "nom")) } не завершён.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-insert-into-2 = Вы вставляете { $a1 } into { $a2 }
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
already-hacked = уже взломано!
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-unauthorized-firmware-access = ОШИБКА: несанкционированный доступ к встроенному ПО.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-already-running-a-compression-test = ОШИБКА: уже выполняется тест сжатия.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-missing-equipment-items-ejected = ОШИБКА: отсутствует оборудование. Предметы извлечены.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-transfer-valve-malfunctioning-item = ОШИБКА: неисправность клапана перекачки. Предметы извлечены.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
beginning-compression-test-opening-trans = Начинается проверка на сжатие. Открытие клапана перекачки.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-an-firmware-issue-was-detected-whi = ОШИБКА: при запуске процесса была обнаружена проблема с прошивкой. Запущен автопатчер.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
issue-resolved-have-a-nice-day = Проблема решена. Хорошего дня!
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
error-no-core-present-during-detonation = ОШИБКА: во время детонации отсутствует ядро.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
resultant-detonation-failed-to-produce-e = В результате взрыва мощность не была достаточной для сжатия { CASE($a1, "acc") }. Предметы извлечены.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
success-resultant-detonation-has-theoret = Успех. Теоретический диапазон взрыва составляет { $a1 }. Требуемый диапазон составлял { $a2 }. Производство ядра завершено.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
transfer-valve-resulted-in-negligible-ex = Клапан перекачки привел к незначительной мощности взрыва. Предметы извлечены.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
a-small-panel-on-side-is-dislaying = Небольшая панель сбоку показывает уведомление. Что-то про прошивку?
# machine draft
anomaly-refinery = очиститель аномалий
    .gen = очистителя аномалий
    .dat = очистителю аномалий
    .acc = очиститель аномалий
    .ins = очистителем аномалий
    .pre = очистителе аномалий
    .gender = male
# machine draft
an-advanced-machine-capable-of-implosion = Сложная машина, способная имплозивным сжатием превращать сырые ядра аномалий в готовые артефакты. Оснащена также новейшей программой прогнозирования взрывов.
