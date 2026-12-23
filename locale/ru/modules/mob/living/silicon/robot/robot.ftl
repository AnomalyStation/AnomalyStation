# machine draft
error-lockdown-is-engaged-please-disenga = ОШИБКА: Включена блокировка. Отключите блокировку, чтобы выбрать модуль.
# machine draft
no-thrusters-are-installed = Двигатели не установлены!
# machine draft
you-activate-your-ion-thrusters = Вы активируете свои ионные двигатели.
# machine draft
you-deactivate-your-ion-thrusters = Вы деактивируете свои ионные двигатели.
# machine draft
alarm-detected-in = --- Обнаружена тревога { CASE($a1, "gen") } в { CASE($a2, "pre") }!
# machine draft
alarm-in-has-been-cleared = --- Тревога { $a1 } в { CASE($a2, "pre") } снята.
# machine draft
cover-locked = крышка заперта
# machine draft
cover-unlocked = крышка разблокирована
# machine draft
chassis-cover-lock-glitches = замок крышки шасси глючит
# machine draft
chassis-cover-locked = крышка корпуса заблокирована
# machine draft
chassis-cover-unlocked = крышка корпуса разблокирована
# machine draft
alert-cyborg-detonation-detected = ТРЕВОГА - Обнаружена детонация киборга: { $a1 }
# machine draft
alert-remote-system-lockdown-override-fa = ТРЕВОГА - не удалось переопределить удалённую блокировку системы.
# machine draft
alert-remote-system-lockdown-override-su = ТРЕВОГА - удалённое переопределение блокировки системы выполнено успешно.
# machine draft
alert-cyborg-successfully-overriden-the = ТРЕВОГА — киборг { CAPITALIZE(CASE($a1, "nom")) } успешно обошёл систему блокировки
# machine draft
headlamp-off = налобный фонарь выключен!
# machine draft
your-headlamp-is-broken-youll-need-a = Ваша налобная лампа сломана! Вам понадобится человек, чтобы заменить её.
# BandaStation: code/modules/modular_computers/computers/item/computer.dm
disrupted = сбой!
# machine draft
oops-something-went-very-wrong-your-mmi = Упс! Что-то пошло совсем не так, ваш ММИ не смог принять ваш разум. Вы стали призраком. Пожалуйста, сообщите об ошибке, чтобы мы могли её исправить.
# machine draft
notice-cyborg-model-change-detected-has = ВНИМАНИЕ - Обнаружена смена модели киборга: { CAPITALIZE(CASE($a1, "nom")) } загрузил{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } модель { CASE($a2, "acc") }.
# machine draft
notice-cyborg-reclassification-detected = ВНИМАНИЕ - Обнаружена переклассификация киборга: { CAPITALIZE(CASE($a1, "nom")) } теперь обозначен как { CASE($a2, "acc") }.
# machine draft
notice-remote-telemetry-lost-with = ВНИМАНИЕ - Потеряна удалённая телеметрия с { CASE($a1, "gen") }.
# machine draft
you-cant-do-that-right-now = Сейчас вы не можете этого сделать!
# machine draft
upgrade-error = Ошибка улучшения.
# machine draft
you-apply-the-upgrade-to = Вы применяете улучшение к { CASE($a1, "dat") }.
# machine draft
new-hardware-detected-identified-as-setu = ----------------{"\u000A"}Обнаружено новое оборудование...Опознано как "<b>{ $a1 }</b>"...Настройка завершена.{"\u000A"}----------------
# BandaStation: code/modules/mob/living/carbon/human/human.dm
really-cant-seem-to-mount = Кажется, { $a1 } не может оседлать { CASE($a2, "acc") }...
# machine draft
unfortunately-just-cant-seem-to-hold-ont = К сожалению, { CAPITALIZE(CASE($a1, "nom")) } никак не мо{ GENDER($a1) ->
       *[male] жет
        [female] жет
        [neuter] жет
        [plural] гут
    } удержать { CASE($a2, "acc") }!
# machine draft
locked-down = заблокировано!
# machine draft
is-knocked-off-of-by-the-charge = { CAPITALIZE(CASE($a1, "nom")) } сброшен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с { CASE($a2, "gen") } зарядом в шасси { CASE($a3, "gen") }, вызванным полем гиперкинетического демпфера!
# machine draft
error-model-installer-reply-timeout-plea = ОШИБКА: тайм-аут ответа установщика модели. Проверьте внутренние соединения.
# machine draft
alert-remote-system-lockdown-engaged-try = ТРЕВОГА - включена удалённая блокировка системы. Попытка взломать подсистему блокировки...
# machine draft
notice-new-cyborg-connection-detected = УВЕДОМЛЕНИЕ - обнаружено подключение нового киборга: <a href='byond://?src={ $a1 };track={ $a2 }'>{ $a3 }</a>
# machine draft
notice-new-cyborg-shell-detected = УВЕДОМЛЕНИЕ - обнаружена новая оболочка киборга: <a href='byond://?src={ $a1 };track={ $a2 }'>{ $a3 }</a>
# machine draft
your-frustration-has-empowered-you-you-c = Досада придала вам сил! Теперь вы быстрее поднимаетесь!
# machine draft
empty-ai-shell = пустая оболочка ИИ-{ $a1 }
    .gen = пустой оболочки ИИ-{ $a1 }
    .dat = пустой оболочке ИИ-{ $a1 }
    .acc = пустую оболочку ИИ-{ $a1 }
    .ins = пустой оболочкой ИИ-{ $a1 }
    .pre = пустой оболочке ИИ-{ $a1 }
    .gender = female
# machine draft
unformatted-cyborg = неформатированный киборг-{ $a1 }
    .gen = неформатированного киборга-{ $a1 }
    .dat = неформатированному киборгу-{ $a1 }
    .acc = неформатированного киборга-{ $a1 }
    .ins = неформатированным киборгом-{ $a1 }
    .pre = неформатированном киборге-{ $a1 }
    .gender = male
# machine draft
unknown-cyborg = неизвестный киборг
    .gen = неизвестного киборга
    .dat = неизвестному киборгу
    .acc = неизвестного киборга
    .ins = неизвестным киборгом
    .pre = неизвестном киборге
    .gender = male
