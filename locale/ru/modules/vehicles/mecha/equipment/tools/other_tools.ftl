# machine draft
unable-to-lock-on = Не удаётся навестись на { CASE($a1, "acc") }!
# machine draft
immune-to-gravitational-impulses-unable = { CAPITALIZE(CASE($a1, "nom")) } невосприимчив{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } к гравитационным импульсам, фиксация невозможна!
# machine draft
locked-on = захват на { CASE($a1, "pre") }.
# machine draft
lock-on-disengaged = Наведение на { CASE($a1, "acc") } отключено.
# machine draft
power-generation-enabled = Выработка энергии включена.
# machine draft
power-generation-disabled = Выработка энергии отключена.
# machine draft
fuel-reserves-depleted = Запасы топлива исчерпаны.
# machine draft
no-power-cell-detected = Батарея не обнаружена.
# machine draft
traces-in-target-minimal-cannot-be-used = { CAPITALIZE(CASE($a1, "nom")) } следов цели минимум! { CAPITALIZE(CASE($a2, "nom")) } нельзя использовать как топливо.
# machine draft
unit-is-full = Устройство заполнено.
# machine draft
unit-of-successfully-loaded = { $a1 } { $a1 ->
        [one] единица
       *[few] единицы
        [many] единиц
    } { CASE($a3, "gen") } успешно загружено.
# machine draft
already-has-this-thruster-package = { CAPITALIZE(CASE($a1, "nom")) } уже имеет этот пакет ускорителей!
# machine draft
enabled = { CAPITALIZE(CASE($a1, "nom")) } включён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
disabled = { CAPITALIZE(CASE($a1, "nom")) } отключен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
does-not-have-the-correct-bolt-configura = У { CASE($a1, "gen") } неверная конфигурация болтов!
# machine draft
hollows-out-and-puts-something-in = { CAPITALIZE(CASE($a1, "nom")) } выдалбливает { CASE($a2, "acc") } и кладёт туда что-то.
# machine draft
you-attach-the-concealed-weapon-bay-to = Вы прикрепляете скрытый оружейный отсек к { CASE($a1, "dat") } внутри оболочки { CASE($a2, "gen") }.
# machine draft
attaches-to = { CAPITALIZE(CASE($a1, "nom")) } прикрепляет { CASE($a2, "acc") } к { CASE($a3, "dat") }.
# machine draft
you-attach-to = Вы прикрепляете { CASE($a1, "acc") } к { CASE($a2, "dat") }.
# machine draft
already-has-a-camera = уже есть камера!
