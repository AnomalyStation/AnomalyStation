# machine draft
the-server-is-shutting-down = Сервер выключается.
# machine draft
too-many-connection-requests-try-again = Слишком много запросов на подключение; попробуйте ещё раз.
# machine draft
this-server-takes-players-through-the-la = Этот сервер принимает игроков через лаунчер.
# machine draft
the-login-is-not-valid-here-or-has = Вход здесь недействителен или устарел; зайдите через лаунчер ещё раз.
# machine draft
the-world-is-still-starting-try-again-in = Мир ещё запускается; попробуйте чуть позже.
# machine draft
that-name-is-held-by-another-account-on = Это имя закреплено за другой учётной записью на этом сервере.
# machine draft
your-account-plays-on-this-server-under = Ваша учётная запись играет на этом сервере под другим именем.
# machine draft
this-server-has-no-session-of-that-name = На этом сервере нет сеанса с таким именем, который можно вернуть.
# machine draft
the-server-is-full = Сервер заполнен.
# machine draft
that-name-is-taken-on-this-server = Это имя уже занято на этом сервере.
# machine draft
the-reconnect-token-does-not-match-that = Токен переподключения не соответствует этому имени.
# machine draft
a-newer-connection-took-this-session-ove = Этот сеанс перехватило более новое подключение.
# machine draft
too-many-commands-the-rate-limit-was-exc = Слишком много команд: превышено ограничение частоты.
# machine draft
the-world-ended-the-connection = Мир разорвал соединение.
# machine draft
the-name-is-empty = Имя пустое.
# machine draft
the-name-has-control-characters-or-is-no = Имя содержит управляющие символы или не является корректным текстом.
# machine draft
the-name-starts-or-ends-with-a-space = Имя начинается или заканчивается пробелом.
# machine draft
the-name-needs-at-least-one-letter-or = В имени должна быть хотя бы одна буква или цифра.
# machine draft
reconnecting = Переподключение...
# machine draft
the-server-is-restarting = Сервер перезапускается...
# machine draft
the-world-could-not-take-the-player-in = Мир не смог принять игрока.
# machine draft
this-server-does-not-collect-bug-reports = Этот сервер не собирает сообщения об ошибках.
# machine draft
you-can-send-another-bug-report-in-secon = Следующее сообщение об ошибке можно отправить через { $a1 } сек.
# machine draft
your-bug-report-could-not-be-saved-pleas = Не удалось сохранить ваше сообщение об ошибке; попробуйте позже.
# machine draft
your-bug-report-was-sent-thank-you = Ваше сообщение об ошибке отправлено. Спасибо!
# machine draft
please-roleplay-correctly = Пожалуйста, отыгрывайте роль как следует!
# machine draft
the-file-could-not-be-sent-to-you = Не удалось отправить вам файл { $a1 } ({ $a2 }); он остаётся на сервере.
# machine draft
you-have-been-kicked-from-the-server-rea = Вы были кикнуты с сервера пользователем { $a1 }. Причина: { $a2 }
# machine draft
you-have-been-kicked-from-the-server = Вы были кикнуты с сервера пользователем { $a1 }.
# machine draft
the-server-console = консоль сервера
# machine draft
the-server-speaks-protocol-the-client = Сервер использует протокол { $a1 }, а клиент — { $a2 }.
# machine draft
the-name-is-longer-than-characters = Имя длиннее, чем допустимо (ограничение: { $a1 }).
# machine draft
client-new-failed = Ошибка client/New: { $a1 }
# machine draft
client-new-refused-the-connection = client/New отклонил подключение.
# machine draft
kicked-by = кем: { $a1 }
# machine draft
kicked-by-reason = кем: { $a1 }, причина: { $a2 }
# machine draft
you-have-been-banned-by-from-the-server = бан выдан: { $a1 }
# machine draft
you-or-another-user-of-this-computer = Вам или другому пользователю этого компьютера или соединения ({ $a1 }) запрещено играть здесь.{"\u000A"}Причина бана: { $a2 }{"\u000A"}Этот бан (ID бана: #{ $a3 }) выдан { $a5 } в раунде с ID { $a6 }. Выдал: { $a4 }.{"\u000A"}{ $a7 }
# machine draft
this-is-a-permanent-ban = Это бессрочный бан.
# machine draft
the-ban-is-for-and-expires-on = {" "}Бан выдан на срок { $a1 } и истекает { $a2 } (по времени сервера).
# machine draft
reason-stickyban-you-or-another-user-of = {"\u000A"}Причина:(StickyBan) Вам или другому пользователю этого компьютера или соединения ({ $a1 }) запрещено играть здесь. Причина бана:{"\u000A"}{ $a2 }{"\u000A"}Этот бан выдан: { $a3 }{"\u000A"}Это бан системы обнаружения обхода банов. Если вы считаете, что это ошибка, подождите РОВНО 6 секунд и попробуйте снова, прежде чем подавать апелляцию.{"\u000A"}
# machine draft
reason-you-are-not-on-the-white-list = {"\u000A"}Причина: вас нет в белом списке этого сервера
# machine draft
you-have-been-banned-by-from = Вам выдан бан ({ WORD($a2) }). Выдал: { $a1 }.
# machine draft
you-have-been-admin-banned-by-from = Вам выдан админ-бан ({ WORD($a2) }). Выдал: { $a1 }.
# machine draft
another-player-has-been-banned-by-from = Другому игроку с вашим IP или CID выдан бан ({ WORD($a2) }). Выдал: { $a1 }.
# machine draft
banned-and-why = { $a1 }{"\u000A"}Причина: { $a2 }
# machine draft
ban-duration = { $a2 ->
        [second] { $a1 } { $a1 ->
            [one] секунду
            [few] секунды
           *[many] секунд
        }
        [hour] { $a1 } { $a1 ->
            [one] час
            [few] часа
           *[many] часов
        }
        [day] { $a1 } { $a1 ->
            [one] день
            [few] дня
           *[many] дней
        }
        [week] { $a1 } { $a1 ->
            [one] неделю
            [few] недели
           *[many] недель
        }
        [month] { $a1 } { $a1 ->
            [one] месяц
            [few] месяца
           *[many] месяцев
        }
        [year] { $a1 } { $a1 ->
            [one] год
            [few] года
           *[many] лет
        }
       *[minute] { $a1 } { $a1 ->
            [one] минуту
            [few] минуты
           *[many] минут
        }
    }
# machine draft
this-ban-is-permanent-the-round-id = Этот бан перманентный. ID раунда: { $a1 }.
# machine draft
this-ban-is-temporary-the-round-id = Этот бан временный, он будет снят через { $a1 }. ID раунда: { $a2 }.
# machine draft
to-appeal-this-ban-go-to = Чтобы обжаловать этот бан, перейдите по адресу { $a1 }
# machine draft
no-ban-appeal-url-set = Адрес для обжалования банов не задан!
# machine draft
has-removed-a-ban-for-your-key = { $a1 }: с вашего ключа снят бан ({ WORD($a2) }).
# machine draft
has-removed-a-ban-for-your-ip = { $a1 }: с вашего IP или CID снят бан ({ WORD($a2) }).
# machine draft
has-reactivated-a-ban-for-your-key = { $a1 }: для вашего ключа восстановлен снятый бан ({ WORD($a2) }).
# machine draft
has-reactivated-a-ban-for-your-ip = { $a1 }: для вашего IP или CID восстановлен снятый бан ({ WORD($a2) }).
# machine draft
has-edited-a-ban-for-your-key = { $a1 }: в бане по вашему ключу изменено: { $a2 }.
# machine draft
has-edited-a-ban-for-your-ip = { $a1 }: в бане по вашему IP или CID изменено: { $a2 }.
