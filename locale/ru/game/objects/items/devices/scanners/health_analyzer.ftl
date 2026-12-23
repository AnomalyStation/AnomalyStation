# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
alt-click-to-toggle-the-limb-damage = Alt+ЛКМ по { CASE($a1, "dat") }, чтобы переключить отображение повреждений конечностей. Ctrl+shift+ЛКМ чтобы распечатать отчёт.
# machine draft
begins-to-analyze-self-with-the-display = { CAPITALIZE(CASE($a1, "nom")) } начинает анализировать себя при помощи { CASE($a3, "gen") }! Дисплей показывает, что { GENDER($a1) ->
        [female] она мертва
        [neuter] оно мертво
        [plural] они мертвы
       *[male] он мёртв
    }!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
you-switch-the-health-analyzer-to-check = Вы переключаете анализатор здоровья на проверку физического состояния.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
you-switch-the-health-analyzer-to-report = Вы переключаете анализатор здоровья на отображение дополнительной информации о ранах.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzes-s-vitals = { CAPITALIZE($a1) } анализирует жизненные показатели { CASE($a2, "gen") }!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
you-stupidly-try-to-analyze-s-vitals = Вы глупо пытаетесь проанализировать жизненные показатели { CASE($a1, "gen") }!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzing-results-for = <span class='info'>Анализ результатов для <b>{ CASE($a1, "gen") }</b> ({ $a2 }):</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
overall-status-unknown = <span class='info ml-1'>Общее состояние: <i>Неизвестно</i></span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-lacks-a-brain = <span class='alert ml-1'>У субъекта отсутствует мозг.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
body-temperature = <span class='info ml-1'>Температура тела: { $a1 }</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
s-biological-structure-is-too-complex-fo = Биологическая структура { CASE($a1, "gen") } слишком сложна для анализатора здоровья.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzes-s-vitals-2 = { CAPITALIZE($a1) } анализирует жизненные показатели { CASE($a2, "gen") }.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzing-vitals = анализ жизненных показателей
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
the-scanner-now-shows-specific-limb-dama = Теперь сканер показывает конкретные повреждения конечностей.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
the-scanner-no-longer-shows-limb-damage = Сканер больше не показывает повреждения конечностей.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
no-scans = нет анализов!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzer-busy = анализатор занят!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
printing-report = печать отчёта...
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
health-scan-report = Отчет сканирования здоровья - { $a1 }
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
logs-cleared = логи очищены
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
this-medical-report-is-applicable-for-me = Данный медицинский отчёт действителен для медицинских вознаграждений.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
deceased = <b>Мёртв</b>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
healthy = <b>{ $a1 }% здоровья</b>
# machine draft
overall-status = { $a1 }<br><span class='info ml-1'>Общее состояние: { $a2 }</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
analyzing-results-for-2 = Анализ результатов для <b>{ CASE($a1, "gen") }</b> ({ $a2 }):
# machine draft
subject-has-been-husked-by = <span class='alert ml-1'>Субъект превратился в хаска. Причина: { $a1 }.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
irreparable-under-normal-circumstances-r = Необратимо. При обычных обстоятельствах оживление возможно только путём пересадки мозга.
# machine draft
desiccation = высушивание
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-has-been-husked-due-to-severe = <span class='alert ml-1'>Субъект был превращён в хаска вследствие значительной потери мягких тканей.</span><br>
# machine draft
surgically-remove-the-source-of-the-infe = Хирургически удалите источник инфекции, обычно расположенный в голове. Если источник не найден, повреждение неустранимо.
# machine draft
zombification = зомбификация
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-has-been-husked-by-mysterious-ca = <span class='alert ml-1'>Субъект был превращён в хаска по мистическим причинам.</span><br>
# machine draft
tend-burns-and-apply-a-de-husking = Обработайте ожоги и примените средство от иссушения, например { CASE($a1, "acc") }.
# machine draft
severe-burns = сильные ожоги
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-has-been-husked = <span class='alert ml-1'>Субъект был превращён в хаска.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
fatigue-level = <span class='alert ml-1'>Уровень усталости: { $a1 }%.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-appears-to-be-suffering-from-fat = <span class='alert ml-1'>Субъект страдает от переутомления.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-major-disabilities = <span class='info ml-1'>Значительные отклонения субъекта: { $a1 }.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-minor-disabilities = <span class='info ml-1'>Незначительные отклонения субъекта: { $a1 }.</span><br>
# machine draft
body-status-damage-brute-burn-toxin-suff = <span class='info ml-1'>Состояние тела:</span><font face='Verdana'><table class='ml-2'><tr><td style='width:7em;'><font color='#ff0000'><b>Урон:</b></font></td><td style='width:5em;'><font color='#ff3333'><b>Механ.</b></font></td><td style='width:4em;'><font color='#ff9933'><b>Ожог</b></font></td><td style='width:4em;'><font color='#00cc66'><b>Токсины</b></font></td><td style='width:8em;'><font color='#00cccc'><b>Удушье</b></font></td></tr><tr><td><font color='#ff3333'><b>Итого:</b></font></td><td><font color='#ff3333'><b>{ $a1 }</b></font></td><td><font color='#ff9933'><b>{ $a2 }</b></font></td><td><font color='#00cc66'><b>{ $a3 }</b></font></td><td><font color='#33ccff'><b>{ $a4 }</b></font></td></tr>
# machine draft
text = <td><font color='#cc3333'>{ WORD($a1) }:</font></td>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
physical-trauma = <tr><td colspan=6><span class='alert ml-2'>&rdsh; Физическая травма: { $a1 }</span></td></tr>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
reattach-or-replace-surgically = Переприсоединить или заменить хирургическим путем.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
dismembered = Ампутирована
# machine draft
text-2 = <td><font color='#cc3333'>{ $a1 }</font></td>
# machine draft
text-3 = <td><font color='#ff9933'>{ $a1 }</font></td>
# machine draft
text-4 = <td><font color='#00cc66'>{ $a1 }</font></td>
# machine draft
text-5 = <td><font color='#33ccff'>{ $a1 }</font></td>
# machine draft
x = { $a1 }x { $a2 }
# machine draft
foreign-object-s = <tr><td colspan=6><span class='alert ml-2'>&rdsh; Инородные предметы: { $a1 }</span></td></tr>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
use-a-hemostat-to-remove = Используйте гемостат для извлечения.
# machine draft
text-6 = { $a1 } ({ $a2 })
# machine draft
organ-status-organ-status = <span class='info ml-1'>Состояние органов:</span><font face='Verdana'><table class='ml-2'><tr><td style='width:8em;'><font color='#ff0000'><b>Орган:</b></font></td>{ $a1 }<td style='width:30em;'><font color='#ff0000'><b>Состояние</b></font></td></tr>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
dmg = <td style='width:4em;'><font color='#ff0000'><b>Урон</b></font></td>
# machine draft
missing = <tr><td><font color='#cc3333'>{ $a1 }:</font></td>{ $a2 }<td><font color='#cc3333'>Отсутствует</font></td></tr>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
genetic-stability = <span class='info ml-1'>Генетическая стабильность: { $a1 }%.</span><br>
# machine draft
text-7 = { $a1 }{ $a2 }
# machine draft
text-8 = "{ $a1 }"
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
derived-mutant = -мутант
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
species = <span class='info ml-1'>Вид: { $a1 }</span><br>
# machine draft
core-temperature-c-f = Температура ядра: { $a1 } &deg;C ({ $a2 } &deg;F)
# machine draft
text-9 = <span class='alert ml-1'>☼ { $a1 } ☼</span><br>
# machine draft
text-10 = <span class='alert ml-1'>❄ { $a1 } ❄</span><br>
# machine draft
text-11 = <span class='info ml-1'>{ $a1 }</span><br>
# machine draft
body-temperature-c-f = Температура тела: { $a1 } &deg;C ({ $a2 } &deg;F)
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
low-cl = НИЗКИЙ { $a1 }%, { $a2 } сл
# machine draft
recommendation-supplement = Рекомендация: добавка { CASE($a1, "gen") }.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
critical-cl = <b>КРИТИЧЕСКИЙ { $a1 }%</b>, { $a2 } сл
# machine draft
supplement = добавка { CASE($a1, "gen") }
# machine draft
transfusion = { $a1 } переливание
# machine draft
immediate-transfusion = немедленное переливание { $a1 }
# machine draft
recommendation = Рекомендация: { $a1 }.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
cl = { $a1 }%, { $a2 } сл
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
can-receive-from-types = Совместимые группы { $a1 }.
# machine draft
alcohol-content = <span class='info ml-1'>Содержание алкоголя в { CASE($a1, "pre") }: { $a2 }%</span><br>
# machine draft
recommendation-2 = Рекомендация:{" "}
# machine draft
charging-by-le-fortified-food = заряжается от обогащённой ЛЭ еды
# machine draft
discharge-into-nearest-undercapacity-apc = разрядка в ближайший ЛКП с недостаточным зарядом
# machine draft
preparation-for-violent-electrocardiac-d = подготовка к бурному электрокардиальному разряду
# machine draft
followed-with-toxins-treatment = { CAPITALIZE($a1) }, затем лечение токсинов.
# machine draft
electrical-charge = <span class='{ $a1 } ml-1'>Электрический заряд: { $a2 }</span><br>
# machine draft
name-type-stage-cure = <span class='alert ml-1'>{ $a1 }<br><div class='ml-2'>Название: { $a2 }.<br>Тип: { $a3 }.<br>Стадия: { $a4 }/{ $a5 }.<br>Лечение: { $a6 }</div></span>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
warning-detected = <b>Внимание: { $a1 } обнаружена</b>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
supply-listed-cure-or-or-treat-with = Примените указанное лекарство или { $a1 }, обеспечьте больного едой и отдыхом.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
time-of-death = <span class='info ml-1'>Время смерти: { $a1 }</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-died-ago = <span class='alert ml-1'><b>Субъект умер { $a1 } назад.</b></span><br>
# machine draft
units-of = <span class='notice ml-2'>{ $a1 } ед. { CASE($a2, "gen") }{ $a3 }<br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
overdosing = ПЕРЕДОЗИРОВКА
# BandaStation: code/datums/brain_damage/phobia.dm
blood = крови
# machine draft
subject-contains-the-following-reagents = <span class='notice ml-1'>В кровотоке пациента содержатся следующие реагенты:</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-contains-no-reagents-in-their-st-2 = <span class='notice ml-1'>Субъект не содержит реагенты в желудке.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-contains-the-following-reagents-2 = <span class='notice ml-1'>Субъект содержит следующие реагенты в желудке:</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-is-addicted-to-the-following-typ = <span class='boldannounce ml-1'>Субъект зависим от следующих видов наркотиков:</span><br>
# machine draft
text-12 = <span class='alert ml-2'>{ $a1 }</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-is-temporally-unstable-stabilisi = <span class='notice ml-1'>Субъект временно нестабилен. Для уменьшения нарушений в организме рекомендуется использовать стабилизирующий агент.</span><br>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
subject-is-extremely-allergic-to-the-fol = <span class='alert ml-1'>У субъекта сильная аллергия на следующие химические вещества:</span><br>
# machine draft
you-notice-how-bright-holo-images-appear = Вы замечаете, как над { $a1 ->
        [wound] раной
       *[other] ранами
    } появляются яркие голоизображения. Они, похоже, полны полезной информации, это упростит лечение!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
various-wounds = различных ран
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
wound = ран
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
makes-a-happy-ping-and-briefly-displays = { CAPITALIZE(CASE($a1, "nom")) } радостно пикает и на короткое время показывает смайлик с несколькими восклицательными знаками! Он рад сообщить, что { $a2 } не имеет ран!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
no-wounds-detected-in-subject = <span class='notice ml-1'>У субъекта не обнаружено ранений.</span>
# machine draft
warning-detected-name-type-stage-cure = <span class='alert ml-1'><b>Внимание: обнаружено: { $a1 }</b><br><div class='ml-2'>Название: { $a2 }.<br>Тип: { $a3 }.<br>Стадия: { $a4 }/{ $a5 }.<br>Лечение: { $a6 }</div></span>
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
makes-a-happy-ping-and-briefly-displays-2 = { CAPITALIZE(CASE($a1, "nom")) } радостно пикает и на короткое время показывает смайлик с несколькими восклицательными знаками! Он рад сообщить, что { $a2 } не имеет болезней!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
makes-a-happy-ping-and = { CAPITALIZE(CASE($a1, "nom")) } издает радостный звуковой сигнал и { $a2 }!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
displays-an-eerily-high-definition-frown = На экране { CASE($a1, "gen") } появляется лицо пугающе высокого разрешения, упрекающее вас за то, что вы просите слишком настойчиво.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
makes-a-disappointed-buzz-and-pricks-you = { CAPITALIZE(CASE($a1, "nom")) } разочарованно жужжит и колет вас за жадность. Ай!
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
scans-for = { CAPITALIZE($a1) } сканирует { CASE($a2, "acc") } на { $a3 }.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
you-scan-for = Вы сканируете { CASE($a1, "acc") } на { $a2 }.
# BandaStation: code/game/objects/items/devices/scanners/health_analyzer.dm
makes-a-sad-buzz-and-briefly-displays = { CAPITALIZE(CASE($a1, "nom")) } издает печальное жужжание и на короткое время показывает грустное лицо, показывая, что не может выполнить сканирование { $a2 }.
# machine draft
level = <span class='{ $a1 } ml-1'>{ $a2 }, уровень: { $a3 }</span> <span class='info'>{ $a4 }</span><br>
# machine draft
alcohol-content-critical = <span class='alert ml-1'>Содержание алкоголя ({ $a1 }): <b>КРИТИЧЕСКОЕ { $a2 }%</b></span><br>
# machine draft
subject-contains-no-reagents-in-their-st = <span class='notice ml-1'>В кровотоке пациента нет реагентов.</span><br>
# machine draft
warning-physical-trauma-detected-in = <span class='alert ml-1'><b>Внимание: обнаружены физические травмы: { $a2 }</b>
# machine draft
scan-health = Проверить здоровье
# machine draft
scan-wounds = Проверить раны
# machine draft
scan-chemicals = Проверить химикаты
# machine draft
saline-glucose-solution = Физиологический раствор с глюкозой
