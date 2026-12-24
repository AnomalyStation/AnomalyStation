# machine draft
the-syndicate = Синдикат
# BandaStation: code/__DEFINES/radio.dm
centcom = ЦК
# machine draft
has-messaged-at = {" "}отправил сообщение { CASE($a1, "dat") }: «{ $a2 }» в { CASE($a3, "pre") }.
# machine draft
this-shuttle-can-be-buyed-only-if = Этот шаттл можно купить только если в этом отделе больше всего сотрудников.
# machine draft
you-have-not-met-the-requirements-for = Вы не выполнили требования для покупки этого шаттла.
# machine draft
has-purchased-for = { $a1 } купил { $a2 } за { $a3 } { $a3 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.{ $a5 }
# BandaStation: code/game/machinery/computer/communications.dm
shuttle-purchase = Покупка шаттла
# machine draft
request-sent = Запрос отправлен.
# machine draft
the-codes-for-the-on-station-nuclear = Коды ядерного самоуничтожения станции запрошены { CASE($a1, "ins") }. Подтверждение или отказ будет отправлен в ближайшее время.
# machine draft
nuclear-self-destruct-codes-requested = Запрошены коды ядерного самоуничтожения
# machine draft
disabled-emergency-maintenance-access-at = {" "}отключил(а) аварийный доступ к техтоннелям в { CASE($a1, "pre") }.
# machine draft
enabled-emergency-maintenance-access-at = {" "}включил(а) аварийный доступ к техтоннелям в { CASE($a1, "pre") }.
# machine draft
there-is-already-an-assigned-captain-or = На борту уже есть назначенный Капитан или исполняющий обязанности Капитана!
# machine draft
there-is-no-safe-code-to-deliver = Нет кода сейфа для доставки на вашу станцию!
# BandaStation: code/game/machinery/computer/communications.dm
due-to-staff-shortages-your-station-has = Из-за нехватки персонала вашей станции была одобрена доставка кодов доступа к запасной ID карте капитана. Доставка с помощью портала произойдёт в { $a1 }. Время ожидания: 120 секунд.
# machine draft
the-shuttle-is-already-in-transit = Шаттл уже в пути.
# machine draft
a-replacement-shuttle-has-already-been-p = Сменный шаттл уже куплен.
# machine draft
made-a-priority-announcement-from = {" "}делает приоритетное объявление из { CASE($a1, "gen") }.
# machine draft
cant-hack = не взломать!
# machine draft
signal-too-weak = сигнал слишком слабый!
# BandaStation: code/game/machinery/computer/communications.dm
attention-crew-sector-monitoring-reports = Внимание экипажу, система секторного мониторинга сообщает о массивном прыжковом следе неизвестного космического судна, направляющегося в вашу систему. Приготовьтесь к возможному контакту.
# BandaStation: code/game/machinery/computer/communications.dm
high-priority-update = { $a1 }: Высокоприоритетное оповещение
# BandaStation: code/controllers/subsystem/dynamic/dynamic_ruleset_midround.dm
attention-crew-it-appears-that-someone-o = Внимание, экипаж! Похоже, кто‑то на вашей станции захватил системы связи и транслирует неизвестный сигнал.
# machine draft
you-get-the-feeling-this-is-a = Вам кажется, что это плохая идея.
# machine draft
the-card-reports-a-long-range-message = Карта сообщает, что дальнее сообщение флоту Синдиката уже отправлено...?
# machine draft
has-changed-the-security-level-to-with = {" "}меняет уровень угрозы на { $a1 } через { CASE($a2, "acc") } в зоне { $a3 }.
# machine draft
the-safe-code-has-already-been-requested = Код от сейфа уже запрошен и доставляется на вашу станцию!
# machine draft
the-safe-code-has-already-been-requested-2 = Код от сейфа уже запрошен и доставлен на вашу станцию!
# machine draft
due-to-unforseen-circumstances-shuttle-p = В связи с непредвиденными обстоятельствами покупка шаттлов больше недоступна.
# machine draft
routing-circuits-scrambled = цепи маршрутизации перепутаны
# machine draft
intercomms-recharging-please-stand-by = Интерком перезаряжается. Ожидайте.
# machine draft
you-need-to-swipe-your-id = Нужно провести вашей ID-картой!
# machine draft
you-are-not-authorized-to-do-this = У вас нет на это полномочий!
# machine draft
central-command-has-placed-a-lock-on = Центральное командование заблокировало уровень тревоги из-за угрозы конца света!
# machine draft
authorization-confirmed-modifying-securi = Авторизация подтверждена. Изменение уровня тревоги.
# machine draft
syserr-l-19833-of-transmit-dm-message = SYSERR @l(19833)of(transmit.dm): !@$ СООБЩЕНИЕ ОТПРАВЛЕНО КОМАНДОВАНИЮ СИНДИКАТА.
# machine draft
message-transmitted-to-syndicate-command = Сообщение отправлено командованию Синдиката.
# machine draft
message-transmitted-to-central-command = Сообщение отправлено Центральному командованию.
# machine draft
backup-routing-data-restored = Резервные данные маршрутизации восстановлены.
# machine draft
lets-out-a-quiet-alarm-as-its = { CAPITALIZE(CASE($a1, "nom")) } издаёт тихий сигнал тревоги: вход в систему перехвачен.
# machine draft
this-was-your-last-free-use-without = Это было последнее бесплатное использование без перезарядки, снова воспользоваться этим можно будет через { $a1 }.
# machine draft
emergency-access-is-still-in-cooldown-fo = Аварийный доступ всё ещё перезаряжается: { $a1 }!
# machine draft
message-to-announce-to-the-station-crew = Сообщение для объявления экипажу станции
# machine draft
announcement = Объявление
# machine draft
holds-down-s-announcement-button-leaving = { CAPITALIZE(CASE($a1, "nom")) } зажимает кнопку объявления ({ $a2 }), оставляя микрофон включённым в неловкой тишине.
# machine draft
you-leave-the-mic-on-in-awkward = Вы оставляете микрофон включённым в неловкой тишине...
# machine draft
you-hear-an-awkward-silence-somehow = Вы каким-то образом слышите неловкую тишину.
