# machine draft
hello-esteemed-medical-staff = Здравствуйте, уважаемый медперсонал!
# machine draft
thank-you-for-your-patronage = Спасибо за покровительство!
# machine draft
already-has-a-wand = уже есть жезл!
# machine draft
stuck-to-your-hand = приклеилось к вашей руке!
# machine draft
snaps-onto = { CAPITALIZE(CASE($a1, "nom")) } защёлкивает { CASE($a2, "acc") } на { CASE($a3, "pre") }!
# machine draft
wand-returned = жезл возвращён
# machine draft
has-been-set-as-the-current-patient = { CAPITALIZE(CASE($a1, "nom")) } назначен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } текущим пациентом.
# machine draft
no-scanner-wand = нет жезла сканера!
# machine draft
scanner-wand-falls = упал сканирующий жезл!
# machine draft
unhooks-the-from = { CAPITALIZE(CASE($a1, "nom")) } отцепляет { CASE($a2, "acc") } от { CASE($a3, "gen") }.
# machine draft
scanner-pulled = сканер вытянут
# machine draft
waves-a-suspicious-card-by-the-s = { CAPITALIZE(CASE($a1, "nom")) } проводит подозрительной картой перед биометрическим сканером { CASE($a2, "gen") }!
# machine draft
sensors-overloaded = датчики перегружены
# machine draft
is-missing-its-scanner = В { CASE($a1, "pre") } отсутствует сканер.
# machine draft
has-its-scanner-clipped-to-the-side = К { CASE($a1, "dat") } прикреплён сканер сбоку. Щёлкните правой кнопкой, чтобы снять.
# machine draft
is-unable-to-interface-with-non-humanoid = { CAPITALIZE(CASE($a1, "nom")) } не может взаимодействовать с не-гуманоидами!
# machine draft
scanner-reset = Сканер сброшен.
# machine draft
patient-out-of-range-resetting-biometric = Пациент вне зоны досягаемости. Сброс биометрии.
# machine draft
alive = Жив.
# machine draft
patient-does-not-show-signs-of-disease = У пациента нет признаков болезни.
# BandaStation: code/game/machinery/civilian_bounty/bounty_machinery.dm
not-applicable = Цель неприменима.
# machine draft
patient-is-not-currently-bleeding = Пациент сейчас не истекает кровью.
# machine draft
patient-either-has-no-blood-or-does = {" "}У пациента либо нет крови, либо она не нужна ему для функционирования.
# machine draft
warning-patient-is-harboring-some-form-o = Внимание: у пациента какая-то вирусная болезнь. Обратитесь за дальнейшей медицинской помощью.
# machine draft
name-type-stage-cure = {"\u000A"}Имя: { $a1 }.{"\u000A"}Тип: { $a2 }.{"\u000A"}Стадия: { $a3 }/{ $a4 }.{"\u000A"}Лекарство: { $a5 }
# machine draft
patient-is-currently-bleeding = {" "}Пациент истекает кровью!
# machine draft
patient-has-levels = {" "}Уровень вещества «{ $a2 }» у пациента: { $a1 }.
# machine draft
dangerously-low = ОПАСНО низкий
# BandaStation: code/modules/clothing/clothing.dm
low = низких
# machine draft
transfusion = переливание ({ $a1 })
# machine draft
a-large-meal = большая трапеза
# machine draft
supplements = { $a1 } добавки
# machine draft
saline-glucose-immediately = немедленно физраствор с глюкозой
# machine draft
seek = {" "}Искать { CASE($a1, "acc") }
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
or = {" "}или{" "}
# machine draft
ignoring-treatment-may-lead-to-death = {" "}Игнорирование лечения может привести к смерти!
# machine draft
patient-has-type = {" "}Группа крови пациента: { $a1 } ({ $a2 }).
# machine draft
patient-is-free-of-unique-brain-trauma = У пациента нет уникальных повреждений мозга.
# machine draft
brain-patterns-normal = Мозговая активность в норме.
# machine draft
severe = семя!!!{" "}
# machine draft
deep-rooted = глубоко укоренившийся{" "}
# machine draft
permanent = постоянный{" "}
# machine draft
cerebral-traumas-detected-patient-appear = Обнаружены церебральные травмы: пациент, по-видимому, страдает от { CASE($a1, "gen") }.
# machine draft
patient-is-not-hallucinating = У пациента нет галлюцинаций.
# machine draft
subject-appears-to-be-hallucinating-sugg = Субъект, похоже, галлюцинирует. Рекомендуемое лечение: антипсихотики, { $a1 } или { $a2 }.
# machine draft
dead = Мертв.
# machine draft
gravely-injured = Тяжело ранен
# machine draft
injured = Ранен
# machine draft
lightly-injured = Легко ранен
# machine draft
the-only-kiosk-is-kiosk-but-is = Единственный киоск — киоск, но единственный пациент — пациент?
# machine draft
breathing-manually = Дыхание вручную.
# machine draft
contact-ntos-site-admin = Свяжитесь с администратором сайта NTOS.
# machine draft
n97-carbon-3-natural-flavoring = 97% углерода, 3% натуральных ароматизаторов
# machine draft
the-ebb-and-flow-wears-us-all = Приливы и отливы со временем изнашивают всех нас.
# machine draft
its-lupus-you-have-lupus = Это волчанка. У вас волчанка.
# machine draft
undergoing-monkey-disease = Идёт обезьянья болезнь.
# machine draft
grave-brain-damage-detected = Обнаружено тяжёлое повреждение мозга.
# machine draft
severe-brain-damage-detected = Обнаружено тяжёлое повреждение мозга.
# machine draft
brain-damage-detected = Обнаружено повреждение мозга.
# machine draft
mild-brain-damage-detected = Обнаружено лёгкое повреждение мозга.
# machine draft
patient-levels-are-currently-reading = { $a1 }: уровень у пациента сейчас { $a2 }%.{ $a3 }{ $a4 }
# machine draft
close-panel = Закрыть панель
# machine draft
deconstruct = Разобрать
# machine draft
open-panel = Открыть панель
# machine draft
secure = Закрепить
# machine draft
unsecure = Открепить
# machine draft
pick-up-scanner-wand = Взять сканер
# machine draft
return-the-scanner-wand = Вернуть сканер
