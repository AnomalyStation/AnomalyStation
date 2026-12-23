# machine draft
you-see-two-s-inside-the-grenade = Вы видите внутри гранаты два экземпляра: { $a1 }.
# machine draft
you-see-a-inside-the-grenade = Вы видите { CASE($a1, "acc") } внутри гранаты.
# machine draft
you-scan-the-grenade-but-detect-nothing = Вы сканируете гранату, но ничего не обнаруживаете.
# machine draft
you-scan-the-grenade-and-detect-the = Вы сканируете гранату и обнаруживаете следующие реагенты:
# machine draft
units-of-in = { CAPITALIZE($a1) } { $a1 ->
        [one] единица
       *[few] единицы
        [many] единиц
    } { CASE($a2, "gen") } в { CASE($a3, "pre") }.
# machine draft
you-detect-no-second-beaker-in-the = Вы не обнаруживаете второй мензурки в гранате.
# machine draft
resetting-trigger = сброс спускового механизма...
# machine draft
trigger-reset = спусковой механизм сброшен
# machine draft
you-lock-the-assembly = Вы блокируете сборку { CASE($a1, "gen") }.
# machine draft
you-need-to-add-at-least-one = Нужно добавить хотя бы одну мензурку перед блокировкой сборки { CASE($a1, "gen") }!
# machine draft
you-disarm = Вы обезоруживаете { CASE($a1, "acc") }.
# machine draft
you-need-to-add-a-wire = Нужно добавить провод!
# machine draft
you-modify-the-time-delay-its-set = Вы меняете задержку времени. Установлено: { $a1 }.
# machine draft
you-unlock-the-assembly = Вы разблокируете сборку { CASE($a1, "gen") }.
# machine draft
you-remove-the-activation-mechanism-from = Вы извлекаете механизм активации из сборки { CASE($a1, "gen") }.
# machine draft
you-open-the-assembly-and-remove-the = Вы открываете сборку { CASE($a1, "gen") } и извлекаете полезную нагрузку.
# machine draft
you-need-one-length-of-coil-to = Для проводки сборки нужен один моток кабеля!
# machine draft
you-rig-the-assembly = Вы собираете заряд { CASE($a1, "gen") }.
# machine draft
is-too-small-to-fit = { CAPITALIZE(CASE($a1, "nom")) } слишком мал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }, чтобы вместить { CASE($a2, "acc") }!
# machine draft
can-not-hold-more-containers = { CAPITALIZE(CASE($a1, "nom")) } не может держать больше контейнеров!
# machine draft
you-add-to-the-assembly = Вы добавляете { CASE($a1, "acc") } в сборку { CASE($a2, "gen") }.
# machine draft
you-prime-activating-its-proximity-senso = Вы взводите { CASE($a1, "acc") }, активируя его датчик движения.
# machine draft
you-prime = Вы взводите { CASE($a1, "acc") }! { $a2 }!
# machine draft
you-set-the-time-release-to-units = Вы выставляете замедлитель на { $a1 } { $a1 ->
        [one] единицу
       *[few] единицы
        [many] единиц
    } за детонацию.
# machine draft
please-enter-a-new-spread-amount = Введите новый радиус разброса
# machine draft
grenade-spread = Разброс гранаты
