# machine draft
analyzes-the-floors-vitals = { CAPITALIZE(CASE($a1, "nom")) } анализирует жизненные показатели пола!
# machine draft
you-stupidly-try-to-analyze-the-floors = Вы глупо пытаетесь проанализировать жизненные показатели пола!
# machine draft
scans-s-cadaver = { CAPITALIZE(CASE($a1, "nom")) } сканирует труп { CASE($a2, "gen") }.
# machine draft
analyzing-cadaver = АНАЛИЗ ТРУПА.
# machine draft
autopsy-report-of = отчёт о вскрытии { $a1 } - { $a2 }
# machine draft
autopsy-report-time-of-autopsy = <center><b>Отчёт о вскрытии</br>Время вскрытия: { $a1 }</b></center>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
shift-time = Время смены: { $a1 }
# machine draft
autopsy-coroner = Вскрытие, коронер - { $a1 }<hr>
# machine draft
analyzing-results-for = Анализ результатов для <b>{ CASE($a1, "gen") }</b>:</br></br>
# machine draft
time-of-death = Время смерти — <b>{ $a1 }</b></br>
# machine draft
subject-has-been-dead-for = Субъект мёртв уже <b>{ $a1 }</b>.<hr>
# machine draft
body-data-damage-brute-burn-toxin-suffoc = <u><b>Данные о теле:</b></u><table class='ml-2'><tr><td style='width:7em;'><b>Урон:</b></td><td style='width:5em;'><b>Механ.</b></td><td style='width:4em;'><b>Ожог</b></td><td style='width:4em;'><b>Токсины</b></td><td style='width:8em;'><b>Удушье</b></td></tr>
# machine draft
physical-trauma-dismembered = <tr><td colspan=6>&rdsh; Физическая травма: <u>Расчленение</u></td></tr>
# machine draft
x = { $a1 }x { $a2 }
# machine draft
foreign-object-s = <tr><td colspan=6><i>&rdsh; Инородные объекты: { $a1 }.</i></td></tr>
# machine draft
physical-trauma-caused-by = <tr><td colspan=6><i>&rdsh; Физическая травма: { $a1 } ({ $a2 }) - Причина: <u>{ $a3 }.</u></i></td></tr>
# machine draft
overall-brute-burn-toxin-suffocation = <tr><td><b>Итого:</b></td><td><b>{ $a1 } Механ.</b></td><td><b>{ $a2 } Ожог</b></td><td><b>{ $a3 } Токсины</b></td><td><b>{ $a4 } Удушье</b></td></tr>
# machine draft
organ-data-organ-dmg-status = <u><b>Данные об органах:</b></u><table class='ml-2'><tr><td style='width:10em;'><b>Орган:</b></td><td style='width:6em;'><b>Урон</b></td><td style='width:30em;'><b>Состояние</b></td></tr>
# machine draft
missing = <tr><td><b>{ WORD($a1) }:</b></td><td>-</td><td><u>Отсутствует</u></td></tr>
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
ok = невредимой
# machine draft
detected-cybernetic-modifications = <b>Обнаружены кибернетические модификации:</b></br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
and = , и{" "}
# machine draft
genetic-stability = <b>Генетическая стабильность:</b> { $a1 }%.</br>
# machine draft
text = { $a1 }{ $a2 }
# machine draft
text-2 = "{ $a1 }"
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
derived-mutant = -мутант
# machine draft
species = <b>Вид:</b> { $a1 }</br>
# machine draft
core-temperature-c-f = <b>Температура ядра:</b> { $a1 } &deg;C ({ $a2 } &deg;F)</br>
# machine draft
body-temperature-c-f = <b>Температура тела:</b> { $a1 } &deg;C ({ $a2 } &deg;F)</br>
# machine draft
subject-is-husked-by = Субъект иссушен:{" "}
# machine draft
desiccation-commonly-caused-by-changelin = Высыхание, обычно вызываемое генокрадами.</br>
# machine draft
stripped-flesh = Содранная плоть.</br>
# machine draft
zombification = Зомбификация.</br>
# machine draft
unknown-causes = Причины неизвестны.</br>
# machine draft
severe-burns = Сильные ожоги.</br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
low-cl = НИЗКИЙ { $a1 }%, { $a2 } сл
# machine draft
critical-cl = <u>КРИТИЧЕСКОЕ { $a1 }%</u>, { $a2 } мл
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
cl = { $a1 }%, { $a2 } сл
# machine draft
type = тип: { $a1 }
# machine draft
level = <b>Уровень { CASE($a1, "gen") }:</b> { $a2 }, { $a3 }</br>
# machine draft
alcohol-content = &rdsh; { $a1 }, содержание алкоголя: { $a2 }%</br>
# machine draft
blood = Кровь
# machine draft
chemical-data = <u>Химические данные:</u></br>
# machine draft
unit-in-bloodstream = <b>{ $a1 }:</b> { $a2 } { $a2 ->
        [one] единица
       *[few] единицы
        [many] единиц
    } в кровотоке.</br>
# machine draft
disease-data = <u>Данные о болезни:</u></br>
# machine draft
disease-name = <b>Название болезни:</b> «{ $a1 }»</br>
# machine draft
transmission-type = <b>Тип передачи:</b> { $a1 }</br>
# machine draft
symptoms = <b>Симптомы:</b></br>
# machine draft
coroners-notes = <b>Заметки патологоанатома:</b>
# machine draft
report-printed = отчёт напечатан
# machine draft
error-cannot-scan-live-cadavers-procure = ОШИБКА! НЕВОЗМОЖНО СКАНИРОВАТЬ ЖИВЫЕ ТРУПЫ. ДОСТАНЬТЕ АНАЛИЗАТОР ЗДОРОВЬЯ ИЛИ УСТРАНИТЕ ПАЦИЕНТА.
