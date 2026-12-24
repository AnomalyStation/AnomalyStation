# machine draft
you-insert = Вы вставляете { CASE($a1, "acc") }.
# machine draft
recycled-unused = Переработано неиспользованное: { $a1 }.
# machine draft
added-to-storage = { CAPITALIZE(CASE($a1, "nom")) } добавлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в хранилище.
# machine draft
there-was-not-enough-genetic-data-to = Генетических данных недостаточно, чтобы извлечь жизнеспособную хромосому.
# machine draft
crispr-charge-added = Заряд CRISPR добавлен.
# machine draft
recycled = Утилизировано { $a1 }.
# machine draft
dna-scrambled = ДНК перемешана.
# machine draft
gene-pulse-failed-the-scanner-occupant-u = Генный импульс не удался: пассажир сканера проходит трансформацию.
# machine draft
enter-a-replacement-sequence = Введите новую последовательность
# machine draft
inherent-gene-replacement = Замена наследственного гена
# machine draft
error-this-mutation-is-anomalous-and-can = ОШИБКА: эта мутация аномальна и не может быть напечатана.
# machine draft
error-this-mutation-is-anomalous-and-can-2 = ОШИБКА: эта мутация аномальна и не может быть сохранена.
# machine draft
mutation-successfully-stored = Мутация успешно сохранена.
# machine draft
disk-storage-is-full = Хранилище диска заполнено.
# machine draft
disk-is-set-to-read-only-mode = Диск в режиме только для чтения.
# machine draft
mutation-successfully-stored-to-disk = Мутация успешно сохранена на диск.
# machine draft
success-new-mutation-has-been-added-to = Успех! Новая мутация добавлена в хранилище консоли.
# machine draft
successfully-mutated = Успешно мутировал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
# machine draft
success-new-mutation-has-been-added-to-2 = Успех! Новая мутация добавлена на диск.
# machine draft
genetic-data-corrupted-unable-to-create = Генетические данные повреждены, невозможно создать инъектор.
# machine draft
advanced-injector-mutation-storage-is-fu = Хранилище мутаций усовершенствованного инъектора заполнено.
# machine draft
extra-mutation-would-make-the-advanced-i = Дополнительная мутация сделает улучшенный инъектор слишком нестабильным.
# machine draft
mutation-successfully-added-to-advanced = Мутация успешно добавлена в продвинутый инъектор.
# machine draft
genetic-data-corrupted-unable-to-apply-g = Генетические данные повреждены, невозможно применить генетические данные.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
activates = { CAPITALIZE(CASE($a1, "nom")) } активируется!
# machine draft
successfully-discovered = Успешно открыто: { $a1 }.
# BandaStation: code/modules/food_and_drinks/machinery/deep_fryer.dm
you-eject-from = Вы вытаскиваете { CASE($a1, "acc") } из { CASE($a2, "gen") }.
# machine draft
activator = активатор ({ $a1 })
    .gen = активатора ({ $a1 })
    .dat = активатору ({ $a1 })
    .acc = активатор ({ $a1 })
    .ins = активатором ({ $a1 })
    .pre = активаторе ({ $a1 })
    .gender = male
# machine draft
mutator = мутатор ({ $a1 })
    .gen = мутатора ({ $a1 })
    .dat = мутатору ({ $a1 })
    .acc = мутатор ({ $a1 })
    .ins = мутатором ({ $a1 })
    .pre = мутаторе ({ $a1 })
    .gender = male
# machine draft
advanced-injector = улучшенный инъектор «{ $a1 }»
    .gen = улучшенного инъектора «{ $a1 }»
    .dat = улучшенному инъектору «{ $a1 }»
    .acc = улучшенный инъектор «{ $a1 }»
    .ins = улучшенным инъектором «{ $a1 }»
    .pre = улучшенном инъекторе «{ $a1 }»
    .gender = male
# machine draft
slot = Слот { $a1 }:{ $a2 }
