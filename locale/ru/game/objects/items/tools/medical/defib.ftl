# machine draft
use-a-screwdriver-to-remove-the-cell = Используйте отвёртку, чтобы вынуть батарею.
# machine draft
it-has-no-power-cell = Нет батареи!
# machine draft
equip-the-unit-first = сначала наденьте устройство!
# BandaStation: code/game/objects/items/devices/vaporizer.dm
removed = батарея извлечена
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
already-has-a-cell = { CAPITALIZE(CASE($a1, "nom")) } уже имеет батарею!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
requires-a-higher-capacity-cell = { CAPITALIZE(CASE($a1, "nom")) } нуждается в более емкой батарее.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-install-a-cell-in = Вы вставляете батарею в { CAPITALIZE(CASE($a1, "acc")) }.
# machine draft
safety-protocols = протоколы безопасности { $a1 ->
        [enabled] включены
       *[disabled] отключены
    }
# machine draft
you-need-a-free-hand-to-hold = Нужна свободная рука, чтобы держать электроды!
# machine draft
beeps-unit-ready = { CAPITALIZE(CASE($a1, "nom")) } пищит: устройство готово.
# machine draft
beeps-charge-depleted = { CAPITALIZE(CASE($a1, "nom")) } пищит: заряд исчерпан.
# machine draft
s-paddles-overextend-and-come-out-of = Дефибрилляторные пластины { CASE($a1, "gen") } вытягиваются и вылетают из ваших рук!
# machine draft
snap-back-into = { CAPITALIZE(CASE($a1, "nom")) } втягивается обратно в { CASE($a2, "acc") }.
# machine draft
beeps-unit-is-recharged = { CAPITALIZE(CASE($a1, "nom")) } пищит: устройство перезаряжено.
# machine draft
is-putting-the-live-paddles-on-chest = { CAPITALIZE(CASE($a1, "nom")) } прикладывает активные электроды дефибриллятора себе к груди! Похоже, это попытка покончить с собой!
# machine draft
the-paddles-snap-back-into-the-main = Электроды отщёлкиваются обратно в основной блок.
# machine draft
beeps-not-enough-charge = { CAPITALIZE(CASE($a1, "nom")) } пищит: недостаточно заряда!
# machine draft
you-must-activate-the-paddles-in-your = Вы должны активировать электроды в активном модуле, прежде чем применять их к кому-либо!
# machine draft
is-recharging = { CAPITALIZE(CASE($a1, "nom")) } перезаряжается!
# machine draft
are-recharging = { CAPITALIZE(CASE($a1, "nom")) } перезаряжаются!
# machine draft
the-instructions-on-dont-mention-how-to = В инструкциях на { CASE($a1, "pre") } не сказано, как оживить это...
# machine draft
you-arent-sure-how-to-revive-that = Вы не уверены, как это оживить...
# machine draft
you-need-to-target-your-patients-chest = Вам нужно целиться { CASE($a1, "ins") } в грудь пациента!
# machine draft
your-heart-is-being-defibrillated = Ваше сердце дефибриллируют!
# machine draft
is-electrocuted-by-contact-with = { CAPITALIZE(CASE($a1, "nom")) } получает удар током из-за контакта с { CASE($a3, "ins") }!
# machine draft
touches-with = { CAPITALIZE(CASE($a1, "nom")) } касается { CASE($a2, "gen") } с помощью { CASE($a3, "gen") }!
# machine draft
begins-to-place-on-s-chest = { CAPITALIZE(CASE($a1, "nom")) } начинает класть { CASE($a2, "acc") } на грудь { CASE($a3, "gen") }.
# machine draft
you-overcharge-the-paddles-and-begin-to = Вы перезаряжаете электроды и начинаете прикладывать их к груди { CASE($a1, "gen") }...
# machine draft
places-on-s-chest = { CAPITALIZE(CASE($a1, "nom")) } кладёт { CASE($a2, "acc") } на грудь { CASE($a3, "gen") }.
# machine draft
you-place-on-s-chest-and-begin = Вы прикладываете { CASE($a1, "acc") } к груди { CASE($a2, "gen") } и начинаете заряжать.
# machine draft
let-out-an-urgent-beep = { CAPITALIZE(CASE($a1, "nom")) } издаёт тревожный писк.
# machine draft
is-dead = { CAPITALIZE(CASE($a1, "nom")) } мёртв{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
shocks-with = <i>{ CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } током с помощью { CASE($a3, "gen") }!
# machine draft
you-shock-with = Вы бьёте { CASE($a1, "acc") } током с помощью { CASE($a2, "gen") }!
# machine draft
thrashes-wildly-clutching-at-chest = { CAPITALIZE(CASE($a1, "nom")) } яростно бьётся, хватаясь за грудь!
# machine draft
you-feel-a-horrible-agony-in-your = Вы чувствуете ужасную муку в груди!
# machine draft
you-begin-to-place-on-s-chest = Вы начинаете класть { CASE($a1, "acc") } на грудь { CASE($a2, "gen") }...
# machine draft
you-place-on-s-chest = Вы кладёте { CASE($a1, "acc") } на грудь { CASE($a2, "gen") }.
# machine draft
buzzes-patients-chest-is-obscured-operat = { CAPITALIZE(CASE($a1, "nom")) } жужжит: грудь пациента закрыта. Операция прервана.
# machine draft
s-body-convulses-a-bit = Тело { CASE($a1, "gen") } слегка сводит судорогой.
# machine draft
recovery-of-patient-impossible-further-a = Восстановление пациента невозможно. Дальнейшие попытки бесполезны.
# machine draft
patients-heart-is-missing = У пациента отсутствует сердце.
# machine draft
patients-heart-too-damaged-replace-or-re = Сердце пациента слишком повреждено, заменить или восстановить и повторить попытку.
# machine draft
tissue-damage-too-severe-repair-and-try = Повреждение тканей слишком тяжёлое, исправьте и попробуйте снова.
# machine draft
patients-body-is-a-mere-husk-repair = Тело пациента — лишь оболочка, исправьте и попробуйте снова.
# machine draft
patients-brain-is-too-damaged-repair-and = Мозг пациента слишком повреждён, исправьте и попробуйте снова.
# machine draft
patients-brain-is-missing-further-attemp = Мозг пациента отсутствует. Дальнейшие попытки бесполезны.
# machine draft
patient-has-been-blacklisted-from-reviva = Пациент внесён в чёрный список на оживление. Дальнейшие попытки тщетны.
# machine draft
patient-is-constructed-from-inorganic-ma = Пациент состоит из неорганических материалов. Дальнейшие попытки бесполезны, хотя ручная реконструкция возможна.
# machine draft
buzzes-resuscitation-failed = { CAPITALIZE(CASE($a1, "nom")) } пищит: реанимация не удалась — { $a2 }
# machine draft
pings-resuscitation-successful = { CAPITALIZE(CASE($a1, "nom")) } пищит: реанимация прошла успешно.
# machine draft
buzzes-patients-heart-is-missing-operati = { CAPITALIZE(CASE($a1, "nom")) } жужжит: сердце пациента отсутствует. Операция прервана.
# machine draft
pings-patients-heart-is-now-beating-agai = { CAPITALIZE(CASE($a1, "nom")) } пищит: сердце пациента снова бьётся.
# machine draft
buzzes-resuscitation-failed-heart-damage = { CAPITALIZE(CASE($a1, "nom")) } жужжит: реанимация не удалась, обнаружено повреждение сердца.
# machine draft
buzzes-patient-is-not-in-a-valid = { CAPITALIZE(CASE($a1, "nom")) } жужжит: Пациент в недопустимом состоянии. Операция прервана.
# machine draft
you-need-to-wield-the-paddles-in = Нужно держать электроды обеими руками, прежде чем применять их к кому-либо!
# machine draft
lets-out-an-urgent-beep-and-lets = { CAPITALIZE(CASE($a1, "nom")) } издаёт тревожный писк, а затем нарастающий гул...
# machine draft
no-intelligence-pattern-can-be-detected = В мозгу пациента не обнаружено признаков разума. Дальнейшие попытки бесполезны.
# machine draft
pings-patients-heart-has-stabilized-furt = { CAPITALIZE(CASE($a1, "nom")) } пищит: Сердце пациента стабилизировалось, может потребоваться повторное применение.
# machine draft
defibrillator = дефибриллятор
    .gen = дефибриллятора
    .dat = дефибриллятору
    .acc = дефибриллятор
    .ins = дефибриллятором
    .pre = дефибрилляторе
    .gender = male
# machine draft
a-device-that-delivers-powerful-shocks-t = Прибор, подающий мощные разряды на съёмные электроды, чтобы реанимировать недееспособных пациентов. Сзади есть кронштейн для настенных креплений и медицинских киборгов.
