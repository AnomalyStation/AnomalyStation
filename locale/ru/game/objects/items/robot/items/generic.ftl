# machine draft
still-recharging = всё ещё перезаряжается!
# BandaStation: code/modules/mob/living/living_defense.dm
s = атаку { CAPITALIZE(CASE($a1, "acc")) }
# machine draft
shocks-with = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } током с помощью { CASE($a3, "gen") }!
# machine draft
shocks-you-with = { CAPITALIZE(CASE($a1, "nom")) } бьёт вас током с помощью { CASE($a2, "gen") }!
# machine draft
prods-with = { CAPITALIZE(CASE($a1, "nom")) } тычет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
prods-you-with = { CAPITALIZE(CASE($a1, "nom")) } тычет в вас { CASE($a2, "ins") }!
# machine draft
power-reset-hugs = Питание сброшено. Обнимашки!
# machine draft
power-increased = Мощность увеличена!
# machine draft
bzzt-electrifying-arms = БЗЗТ. Электризуем руки...
# machine draft
error-arm-actuators-overloaded = ОШИБКА: ПРИВОДЫ РУК ПЕРЕГРУЖЕНЫ.
# machine draft
playfully-boops-on-the-head = { CAPITALIZE(CASE($a1, "nom")) } игриво тыкает { CASE($a2, "acc") } в голову!
# machine draft
you-playfully-boop-on-the-head = Вы игриво тыкаете { CASE($a1, "acc") } в голову!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
shakes-trying-to-get-up = { CAPITALIZE(CASE($a1, "nom")) } трясет { CASE($a2, "acc") }, пытаясь { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } поднять!
# machine draft
you-shake-trying-to-get-up = Вы трясёте { CASE($a1, "acc") }, пытаясь поднять { CASE($a2, "acc") }!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
hugs-to-make-feel-better = { CAPITALIZE(CASE($a1, "nom")) } обнимает { CASE($a2, "acc") }, чтобы поднять { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# BandaStation: code/modules/mob/living/carbon/carbon_defense.dm
you-hug-to-make-feel-better = Вы обнимаете { CASE($a1, "acc") }, чтобы поднять { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } настроение!
# machine draft
pets = { CAPITALIZE(CASE($a1, "nom")) } гладит { CASE($a2, "acc") }!
# machine draft
you-pet = Вы гладите { CASE($a1, "acc") }!
# machine draft
bops-on-the-head = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } по голове!
# machine draft
you-bop-on-the-head = Вы бьёте { CASE($a1, "acc") } по голове!
# machine draft
hugs-in-a-firm-bear-hug-looks = { CAPITALIZE(CASE($a1, "nom")) } крепко обнимает { CASE($a2, "acc") } медвежьей хваткой! { CAPITALIZE(CASE($a3, "nom")) } выглядит неуютно...
# machine draft
you-hug-firmly-to-make-feel-better = Вы крепко обнимаете { CASE($a1, "acc") }, чтобы { CASE($a2, "dat") } стало лучше! { CAPITALIZE(CASE($a3, "nom")) } выглядит неловко...
# machine draft
electrocutes-with-touch = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } током своим прикосновением!
# machine draft
you-electrocute-with-your-touch = Вы бьёте { CASE($a1, "acc") } током своим прикосновением!
# machine draft
shocks = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } током!
# machine draft
you-shock = Вы бьёте { CASE($a1, "acc") } током!
# machine draft
shocks-it-does-not-seem-to-have = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a2, "acc") } током. Похоже, это не имеет эффекта
# machine draft
you-shock-to-no-effect = Вы бьёте { CASE($a1, "acc") } током без эффекта.
# machine draft
crushes-in-grip = { CAPITALIZE(CASE($a1, "nom")) } давит { CASE($a2, "acc") } своей хваткой!
# machine draft
you-crush-in-your-grip = Вы давите { CASE($a1, "acc") } хваткой!
# machine draft
crushes = { CAPITALIZE(CASE($a1, "nom")) } давит { CASE($a2, "acc") }!
# machine draft
you-crush = Вы давите { CASE($a1, "acc") }!
# machine draft
you-toggle-to-mode = Вы переключаете { CASE($a1, "acc") } в режим «{ $a2 }».
# machine draft
is-unpowered = { CAPITALIZE(CASE($a1, "nom")) } обесточен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-connect-to-s-power-line = Вы подключаетесь к линии питания { CASE($a1, "gen") }...
# machine draft
you-stop-charging-yourself = Вы перестаёте заряжать себя.
# machine draft
has-no-power-cell = В { CASE($a1, "pre") } нет батареи!
# machine draft
has-no-power-port = У { CASE($a1, "gen") } нет порта питания!
# machine draft
has-no-power = У { CASE($a1, "gen") } нет питания!
# machine draft
you-connect-to-s-power-port = Вы подключаетесь к порту питания { CASE($a1, "gen") }...
# machine draft
is-already-charged = { CAPITALIZE(CASE($a1, "nom")) } уже заряжен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-stop-charging = Вы прекращаете зарядку { CASE($a1, "gen") }.
# machine draft
safeties-shorted = предохранители замкнуты
# machine draft
safeties-reset = предохранители сброшены
# machine draft
the-device-is-still-recharging = Устройство всё ещё перезаряжается!
# machine draft
you-dont-have-enough-charge-to-do = У вас недостаточно заряда для этого!
# machine draft
blares-out-a-near-deafening-siren-from = { CAPITALIZE(CASE($a1, "nom")) } издаёт из динамиков почти оглушительный вой сирены!
# machine draft
your-siren-blares-around-you = Ваша сирена воет вокруг вас!
# machine draft
your-siren-blares-around-and-confuses-yo = Ваша сирена воет вокруг и сбивает вас с толку!
# machine draft
the-siren-pierces-your-hearing = Сирена режет ваш слух!
# machine draft
human-harm = ВРЕД ЛЮДЯМ
# machine draft
notice-peacekeeping-harm-alarm-used-by = ВНИМАНИЕ - «ТРЕВОГА ВРЕДА» миротворцев использована: { $a1 }
# machine draft
bzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzt = БЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗЗТ
