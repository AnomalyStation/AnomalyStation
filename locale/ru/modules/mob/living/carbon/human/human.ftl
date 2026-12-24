# machine draft
no-longer-wearing-that-id-card = { CAPITALIZE(WORD($a1)) } больше не нос{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } эту ID-карту.
# machine draft
you-dont-have-that-good-of-a = У вас не такая хорошая память. Осмотрите { CASE($a1, "acc") } ещё раз.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
you-cant-make-out-that-id-anymore = Вы больше не можете разобрать ID-карту.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
you-cant-make-out-that-id-from = Вы не можете разобрать ID-карту отсюда.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
this-is-s-id-card = Это <em>ID-карта { CASE($a1, "gen") }</em>.
# machine draft
name = &bull; Имя: { $a1 ->
        [Unknown] неизвестно
       *[other] { $a1 }
    }
# machine draft
job = &bull; Должность: { $a1 ->
        [Unassigned] не назначена
       *[other] { $a1 }
    }
# machine draft
age = &bull; Возраст: { $a1 ->
        [Unknown] неизвестно
       *[other] { $a1 }
    }
# machine draft
gender = &bull; Пол: { $a1 ->
        [Unknown] неизвестно
        [male] мужской
        [female] женский
       *[other] { $a1 }
    }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
blood-type = &bull; Тип крови: { $a1 }
# machine draft
species = &bull; Вид: { $a1 ->
        [Unknown] неизвестен
       *[other] { $a1 }
    }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
its-too-late-to-use-this-now = Уже поздно использовать это!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
no-external-injuries-detected = Не обнаружены внешние повреждения.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
physical-trauma-analysis = <b>Анализ ушибов на коже:</b>
# BandaStation: code/modules/mob/living/carbon/human/human.dm
received-minor-physical-injuries = имеет незначительные ушибы.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
been-seriously-damaged = имеет сильные повреждения.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
sustained-major-trauma = имеет серьезные повреждения!
# machine draft
appears-to-have = <span class='{ $a1 }'>{ CAPITALIZE(CASE($a2, "nom")) } выглядит так, будто { $a3 }</span>
# BandaStation: code/modules/mob/living/carbon/human/human.dm
analysis-of-skin-burns = <b>Анализ ожогов на коже:</b>
# BandaStation: code/modules/mob/living/carbon/human/human.dm
signs-of-minor-burns = имеет незначительные ожоги.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
serious-burns = имеет сильные ожоги.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
major-burns = имеет серьезные ожоги!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
patient-has-signs-of-suffocation-emergen = Пациент имеет признаки удушья, может быть потребована экстренная помощь.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
gathered-data-is-inconsistent-with-the-a = Собранные данные не согласуются с результатами анализа, возможная причина: отравление.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
error-invalid-access = ОШИБКА: Недостаточно доступа.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
specify-a-new-physical-status-for-this = Укажите новый физический статус для этой личности.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
medical-hud = Медицинский HUD
# BandaStation: code/modules/mob/living/carbon/human/human.dm
specify-a-new-mental-status-for-this = Укажите новый ментальный статус для этой личности.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
detected-physiological-traits = <span class='notice ml-1'>Обнаружены физиологические черты:</span>{"\u000A"}<span class='notice ml-2'>{ $a1 }</span>
# BandaStation: code/modules/mob/living/carbon/human/human.dm
no-physiological-traits-found = <span class='notice ml-1'>Физиологические черты не были обнаружены.</span>
# BandaStation: code/modules/mob/living/carbon/human/human.dm
error-invalid-access-2 = ОШИБКА: Недостаточно доступа.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
error-can-not-identify-target = ОШИБКА: Невозможно идентифицировать цель.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
error-unable-to-locate-data-core-entry = ОШИБКА: Невозможно найти запись в базе данных по цели.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
specify-a-new-criminal-status-for-this = Укажите новый криминальный статус для этой личности.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
security-hud = Охранный HUD
# BandaStation: code/modules/mob/living/carbon/human/human.dm
name-2 = <b>Имя:</b> { $a1 }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
criminal-status = {"\u000A"}<b>Криминальный статус:</b> { $a1 }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
citations = {"\u000A"}<b>Штрафы:</b> { $a1 }
# machine draft
note = {"\u000A"}<b>Примечание:</b> { $a1 ->
        [None] нет
       *[other] { $a1 }
    }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
rapsheet-incidents = {"\u000A"}<b>Уголовное дело:</b> { $a1 } инцидентов
# BandaStation: code/modules/mob/living/carbon/human/human.dm
redacted = {"\u000A"}-- РЕДАКТИРОВАНО --
# BandaStation: code/modules/mob/living/carbon/human/human.dm
crime = {"\u000A"}<b>Преступление:</b> { $a1 }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
details = {"\u000A"}<b>Описание:</b> { $a1 }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
added-by-at = {"\u000A"}{ $a1 } добавляет в { $a2 }
# BandaStation: code/modules/mob/living/carbon/human/human.dm
citation-crime = Причина штрафа
# BandaStation: code/modules/mob/living/carbon/human/human.dm
citation-fine = Размер штрафа
# machine draft
you-have-been-fined-for-fines-may = Вас оштрафовали на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } за '{ $a3 }'. Штрафы можно оплатить в службе безопасности.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
crime-name = Название преступления
# BandaStation: code/modules/mob/living/carbon/human/human.dm
successfully-added-a-crime = Преступление успешно добавлено.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
security-note = Примечание для охраны
# BandaStation: code/modules/mob/living/carbon/human/human.dm
security-records = Записи охраны
# machine draft
no-exposed-skin-on = нет открытой кожи на { CASE($a1, "pre") }!
# machine draft
dead = { CAPITALIZE(WORD($a1)) } мёртв{ GENDER($a1) ->
        [female] а
        [neuter] о
        [plural] ы
       *[other] {""}
    }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
remove-mask-first = снимите { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } маску!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
is-trying-to-perform-cpr-on = { CAPITALIZE(CASE($a1, "nom")) } пытается провести СЛР { CASE($a2, "dat") }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
you-try-to-perform-cpr-on-hold = Вы пытаетесь провести СЛР { CASE($a1, "dat") }!... Стойте на месте!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
performs-cpr-on = { CAPITALIZE(CASE($a1, "nom")) } проводит СЛР { CASE($a2, "dat") }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
you-perform-cpr-on = Вы проводите СЛР { CASE($a1, "dat") }.
# BandaStation: code/modules/mob/living/carbon/human/human.dm
still-isnt-up-you-try-harder = { CAPITALIZE(CASE($a1, "nom")) } всё ещё лежит! Вы стараетесь усерднее!
# machine draft
you-cant-fireman-carry-while-standing = Вы не можете взвалить { CASE($a1, "acc") } на плечи, пока { GENDER($a1) ->
        [female] она
        [neuter] оно
        [plural] они
       *[other] он
    } сто{ GENDER($a1) ->
        [plural] ят
       *[other] ит
    } на ногах!
# machine draft
starts-lifting-onto-back = { CAPITALIZE(CASE($a1, "nom")) } начинает взваливать { CASE($a3, "acc") } себе на спину...
# machine draft
you-start-to-lift-onto-your-back = Вы начинаете взваливать { CASE($a2, "acc") } себе на спину...
# BandaStation: code/modules/mob/living/carbon/human/human.dm
fails-to-fireman-carry = { CAPITALIZE(CASE($a1, "dat")) } не удается поднять { CASE($a2, "acc") } на плечи!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
you-cant-piggyback-ride-right-now = Вы не можете сейчас прокатиться на { CASE($a1, "pre") }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
starts-to-climb-onto = { CAPITALIZE(CASE($a1, "nom")) } начинает залазить на { CASE($a2, "acc") }...
# BandaStation: code/modules/mob/living/carbon/human/human.dm
fails-to-climb-onto = { CAPITALIZE(CASE($a1, "dat")) } не удается залезь на { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
cant-hang-onto = { CAPITALIZE(CASE($a1, "nom")) } не может удержаться на { CASE($a2, "pre") }!
# BandaStation: code/modules/mob/living/carbon/human/human.dm
really-cant-seem-to-mount = Кажется, { $a1 } не может оседлать { CASE($a2, "acc") }...
# BandaStation: code/modules/mob/living/carbon/human/human.dm
pulls-from-your-grip = { CAPITALIZE(CASE($a1, "nom")) } утягивает { CASE($a2, "acc") } от вас!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
dry-heaves = { CAPITALIZE(CASE($a1, "nom")) } всухую тужится!
# BandaStation: code/modules/mob/living/carbon/carbon.dm
you-try-to-throw-up-but-theres = Вы пытаетесь блевать, но в желудке ничего нет!
# machine draft
remove-your-mask-first = сначала снимите маску!
# machine draft
you-dont-have-lungs = у вас нет лёгких!
# machine draft
your-lungs-are-too-damaged = ваши лёгкие слишком повреждены!
# machine draft
you-fail-to-perform-cpr = СЛР не удалась!
# machine draft
you-cant-breathe = вы не можете дышать!
# machine draft
you-feel-a-breath-of-fresh-air = Вы чувствуете глоток свежего воздуха... ощущение, которое вам незнакомо...
# machine draft
you-feel-a-breath-of-fresh-air-2 = Вы чувствуете глоток свежего воздуха... но легче вам не становится...
# machine draft
you-feel-a-breath-of-fresh-air-3 = Вы чувствуете, как глоток свежего воздуха наполняет лёгкие... Как хорошо...
# machine draft
raaaaaaaargh = ;РААААААААРГХ!
# machine draft
hnnnnnnnnnggggggh = ;ХННННННННГГГГГГХ!
# machine draft
gwaaaaaaaarrrhhh = ;ГВААААААААРРРХХХ!
# machine draft
nnnnnnnngggggggghh = ННННННННГГГГГГГГХХ!
# machine draft
aaaaaaarrrgh = ;ААААААААРРРГХ!
