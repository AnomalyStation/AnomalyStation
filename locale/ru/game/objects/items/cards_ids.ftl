# BandaStation: code/modules/mob/living/carbon/human/human.dm
unassigned = Не поставлена
# machine draft
account-transfer = Перевод на счёт
# BandaStation: code/game/objects/items/cards_ids.dm
minor = {" "}<b>(НЕСОВЕРШЕННОЛЕТНИЙ)</b>
# BandaStation: code/game/objects/items/cards_ids.dm
shows-you = { CAPITALIZE($a1) } показывает вам: { $a2 } { $a3 }{ $a4 }.
# BandaStation: code/game/objects/items/cards_ids.dm
you-show = Вы показываете { $a1 }{ $a2 }.
# machine draft
project-pay-stand = Проектный платёжный стенд
# BandaStation: code/game/objects/items/cards_ids.dm
show-id = Показать ID
# BandaStation: code/game/objects/items/cards_ids.dm
insert = Вставить
# BandaStation: code/game/objects/items/cards_ids.dm
insert-2 = Вставить?
# BandaStation: code/game/objects/items/cards_ids.dm
assign-account = Привязать аккаунт
# BandaStation: code/game/objects/items/cards_ids.dm
withdraw = Вывести кредиты
# BandaStation: code/game/objects/items/cards_ids.dm
toggle-honorific = Переключить звание
# machine draft
insert-into-card = Вставить в карту
# machine draft
still-recharging = всё ещё перезаряжается
# machine draft
no-account = нет счёта!
# machine draft
you-need-a-valid-bank-account-to = Для этого нужен действующий банковский счёт.
# machine draft
no-space = нет места
# machine draft
you-need-to-be-standing-on-or = Для этого нужно стоять на открытой плитке или рядом с ней.
# machine draft
must-be-between-3-42-characters = Должно быть от 3 до 42 символов.
# BandaStation: code/game/objects/items/cards_ids.dm
your-id-smartly-rejects-the-strange-shar = Ваша ID-карта ловко отклоняет странный осколок стекла. Кто бы мог подумать, что на самом деле он не представляет ценности!
# machine draft
you-stuff-the-contents-into-the-card = Вы вставляете содержимое на карту! Оно исчезает в клубах блюспейс-дыма, пополняя привязанный счёт на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# BandaStation: code/game/objects/items/cards_ids.dm
doesnt-have-a-linked-account-to-deposit = У { CASE($a1, "acc") } нет привязанного аккаунта, на который можно было бы внести { CASE($a2, "acc") }!
# BandaStation: code/game/objects/items/cards_ids.dm
doesnt-seem-to-be-worth-anything = { CASE($a1, "acc") } кажется, ничего не стоит!
# BandaStation: code/game/objects/items/cards_ids.dm
system-deposit = Система: Пополнение
# machine draft
you-stuff-into-it-disappears-in-a = Вы засовываете { CASE($a1, "acc") } в { CASE($a2, "acc") }. Оно исчезает в небольшом облачке блюспейс-дыма, добавляя { $a3 } { $a3 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } на связанный счёт.
# machine draft
you-insert-into-adding-to-the-linked = Вы вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }, добавляя { $a3 } { $a3 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } на связанный счёт.
# machine draft
the-linked-account-now-reports-a-balance = Текущий баланс счёта: { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# BandaStation: code/game/objects/items/cards_ids.dm
doesnt-have-a-linked-account-to-deposit-2 = { CASE($a1, "acc") } нет привязанного аккаунта для пополнения!
# BandaStation: code/game/objects/items/cards_ids.dm
you-must-be-holding-the-id-to = Вы должны держать ID-карту, чтобы продолжить!
# BandaStation: code/game/objects/items/cards_ids.dm
enter-the-account-id-to-associate-with = Введите номер аккаунта для привязки к этой карте.
# BandaStation: code/game/objects/items/cards_ids.dm
link-bank-account = Привязать банковский аккаунт
# BandaStation: code/game/objects/items/cards_ids.dm
the-account-id-was-already-assigned-to = Аккаунт уже был присвоен этой карте.
# BandaStation: code/game/objects/items/cards_ids.dm
the-account-id-number-provided-is-invali = Номер счёта является недействительным.
# machine draft
the-provided-account-has-been-linked-to = Указанный аккаунт был привязан к этой ID-карте. На нём { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# BandaStation: code/game/objects/items/cards_ids.dm
choose-an-action = Выберите действие
# BandaStation: code/game/objects/items/cards_ids.dm
bank-account = Аккаунт банка
# BandaStation: code/game/objects/items/cards_ids.dm
withdraw-2 = Вывести
# BandaStation: code/game/objects/items/cards_ids.dm
pay-debt = Погасить долг
# BandaStation: code/game/objects/items/cards_ids.dm
this-cards-account-is-unassigned-would-y = Счёт к этой карте не привязан. Хотите привязать банковский счёт?
# BandaStation: code/game/objects/items/cards_ids.dm
link-account = Привязать аккаунт
# BandaStation: code/game/objects/items/cards_ids.dm
leave-unassigned = Оставить незаполненным
# machine draft
how-much-do-you-want-to-withdraw = Сколько вы хотите вывести? (Макс.: { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    })
# BandaStation: code/game/objects/items/cards_ids.dm
withdraw-funds = Вывести средства
# BandaStation: code/datums/station_traits/neutral_traits.dm
system-withdrawal = Система: Вывод средств
# BandaStation: code/game/objects/items/cards_ids.dm
error-the-linked-account-requires-more-t = ОШИБКА: Для вывода средств с привязанного аккаунта требуется на { $a1 } кр. больше.
# machine draft
you-withdraw-into-a-holochip = Вы выводите { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } в голочип.
# machine draft
how-much-do-you-want-to-pay = Сколько вы хотите заплатить? (Макс.: { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    })
# BandaStation: code/game/objects/items/cards_ids.dm
debt-payment = Выплата долга
# machine draft
you-pay-of-a-debt-to-go = Вы заплатили { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } из долга в { $a3 } кр. Осталось выплатить { $a5 } кр.
# machine draft
you-pay-the-last-of-your-debt = Вы выплатили остаток долга — { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } — и погасили его. Поздравляем!
# machine draft
the-account-linked-to-the-id-belongs = Аккаунт, привязанный к ID-карте, принадлежит '{ $a1 }', баланс: { $a2 } { $a2 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
# machine draft
the-linked-to-the-id-reports-a = Счёт «{ $a1 }», привязанный к ID-карте, показывает баланс { $a2 } кр.
# BandaStation: code/game/objects/items/cards_ids.dm
alt-right-click-the-id-to-set = Alt-ПКМ, чтобы привязать ID-карту к банковскому счёту.
# BandaStation: code/game/objects/items/cards_ids.dm
hmm-yes-this-id-was-issued-from = Хмм... да, этот ID был выдан Центральным Командованием!
# BandaStation: code/game/objects/items/cards_ids.dm
this-id-was-created-in-this-sector = Этот ID был сделан в этом секторе, не Центральным Командованием.
# BandaStation: code/game/objects/items/cards_ids.dm
look-at-that-subtle-coloring-the-tastefu = Посмотрите, какой нежный оттенок... На изысканную толщину. Боже мой, на нём даже есть водяной знак...
# BandaStation: code/game/objects/items/cards_ids.dm
theres-more-information-below-you-can-lo = <i>Ниже приведена более подробная информация, вы можете просмотреть её ещё раз, чтобы рассмотреть поближе...</i>
# BandaStation: code/game/objects/items/cards_ids.dm
you-examine-closer-and-note-the-followin = <i>Вы рассматриваете { CASE($a1, "acc") } ближе, и подмечаете...</i>
# machine draft
the-card-indicates-that-the-holder-is = Карта указывает, что владельцу { $a1 } { $a1 ->
        [one] год
       *[few] года
        [many] лет
    }. { $a2 }
# BandaStation: code/game/objects/items/cards_ids.dm
minor-do-not-serve-alcohol-or-tobacco = НЕСОВЕРШЕННОЛЕТНИЙ: НЕ ПОДАВАТЬ АЛКОГОЛЬ ИЛИ ТАБАК
# machine draft
theres-mining-point-loaded-onto-the-card = На банковский счёт карты загружено { $a1 } { $a1 ->
        [one] очко
       *[few] очка
        [many] очков
    } добычи.
# machine draft
the-account-is-currently-indebted-for-of = На данный момент на счёте имеется задолженность в размере { $a1 } { $a1 ->
        [one] кредита
        [few] кредитов
       *[many] кредитов
    }. { $a3 }% заработанных средств пойдёт на её погашение.
# machine draft
the-reports-a-balance-of = Баланс счёта «{ $a1 }»: { $a2 } кр.
# BandaStation: code/game/objects/items/cards_ids.dm
alt-click-the-id-to-pull-money = Alt-ЛКМ, чтобы снять деньги с ID-карты в виде голочипов.
# BandaStation: code/game/objects/items/cards_ids.dm
you-can-insert-into-the-linked-account = Вы можете вставлять кредиты на привязанный аккаунт, прикладывая голочипы, наличку или монеты на ID-карту.
# BandaStation: code/game/objects/items/cards_ids.dm
alt-right-click-the-id-to-change = Alt-ПКМ, чтобы поменять привязанный банковский аккаунт.
# BandaStation: code/game/objects/items/cards_ids.dm
there-is-an-active-civilian-bounty = <b>Активные гражданские заказы.</b>
# BandaStation: code/game/objects/items/cards_ids.dm
quantity = Количество: { $a1 }
# BandaStation: code/game/objects/items/cards_ids.dm
reward = Награда: { $a1 }
# BandaStation: code/game/objects/items/cards_ids.dm
if-you-lose-this-id-card-you = Если вы потеряете ID-карту, то можете восстановить аккаунт нажав Alt+ЛКМ на пустой ID-карте, когда держите его или введя номер аккаунта.
# BandaStation: code/game/objects/items/cards_ids.dm
there-is-no-registered-account-linked-to = Нет привязанного аккаунта к этой ID-карте. Alt-ЛКМ, чтобы добавить аккаунт.
# BandaStation: code/game/objects/items/cards_ids.dm
is-something-wrong-youre-sweating = Что-то не так? { $a1 }... ты потеешь.
# machine draft
s-id-card = ID-карта «{ $a1 }»
    .gen = ID-карты «{ $a1 }»
    .dat = ID-карте «{ $a1 }»
    .acc = ID-карту «{ $a1 }»
    .ins = ID-картой «{ $a1 }»
    .pre = ID-карте «{ $a1 }»
    .gender = female
# machine draft
intern = Стажёр { WORD($a1) }
# BandaStation: code/game/objects/items/cards_ids.dm
intern-2 = Стажёр
# machine draft
text = { $a1 } ({ WORD($a2) })
    .gen = { CASE($a1, "gen") } ({ WORD($a2) })
    .dat = { CASE($a1, "dat") } ({ WORD($a2) })
    .acc = { CASE($a1, "acc") } ({ WORD($a2) })
    .ins = { CASE($a1, "ins") } ({ WORD($a2) })
    .pre = { CASE($a1, "pre") } ({ WORD($a2) })
    .gender = { GENDER($a1) }
# machine draft
text-2 = { $a1 } { $a2 }
# machine draft
text-3 = { $a1 }{ $a2 }
# machine draft
departmental-card = ведомственная карта ({ $a1 })
# machine draft
provides-access-to-the = Даёт доступ к { CASE($a1, "dat") }.
# BandaStation: code/game/objects/items/cards_ids.dm
withdrawing-is-not-compatible-with-this = Снятие средств не совместимо с данным дизайном карты.
# BandaStation: code/game/objects/items/cards_ids.dm
recolor-id = Перекрасить ID
# BandaStation: code/game/objects/items/cards_ids.dm
take-the-cap-off-first = сначала снимите колпачок!
# machine draft
text-4 = {" "}({ WORD($a1) })
# BandaStation: code/game/objects/items/cards_ids.dm
only-authorized-representatives-of-nanot = Только уполномоченные представители Нанотрейзен могут пользоваться этой картой.
# BandaStation: code/game/objects/items/cards_ids.dm
set-sentence-time = Установить время приговора
# BandaStation: code/game/machinery/barsigns.dm
access-denied = в доступе отказано!
# BandaStation: code/game/objects/items/cards_ids.dm
resetting-prisoner-id-to-default-paramet = Сброс параметров ID-карты заключённого.
# BandaStation: code/game/objects/items/cards_ids.dm
sentence-time-in-seconds = Время приговора в секундах
# BandaStation: code/game/objects/items/cards_ids.dm
sentencing = Приговор
# BandaStation: code/game/objects/items/cards_ids.dm
you-set-the-sentence-time-to = Вы установили время приговора на { $a1 }.
# BandaStation: code/game/objects/items/cards_ids.dm
sentence-started-welcome-to-the-corporat = Приговор вступил в силу. Добро пожаловать в корпоративный реабилитационный центр!
# BandaStation: code/game/objects/items/cards_ids.dm
the-digital-timer-on-the-card-is = Цифровой таймер на карте установлен на { $a1 }. Таймер запустится, когда заключённый пройдёт через сканеры тюремных ворот.
# BandaStation: code/game/objects/items/cards_ids.dm
the-digital-timer-on-the-card-has = На цифровом таймере карты осталось ноль секунд. Вы выходите другим, но свободным человеком.
# BandaStation: code/game/objects/items/cards_ids.dm
the-digital-timer-on-the-card-has-2 = На цифровом таймере карты осталось { $a1 }. Не совершай преступление, если не можешь отбыть срок.
# machine draft
a-security-id-on-the-card-to = { CAPITALIZE($a1) } ID-картой службы безопасности по этой карте, чтобы { $a2 ->
        [re] заново задать
       *[other] задать
    } срок заключения.
# machine draft
swipe = Провести
# machine draft
remember-to-the-card-on-a-genpop = Не забудьте { $a1 } картой по шкафчику общего блока, чтобы привязать её.
# BandaStation: code/game/objects/items/cards_ids.dm
swipe-2 = провести
# BandaStation: code/game/objects/items/cards_ids.dm
sentence-time-has-been-served-thank-you = Срок наказания отбыт. Благодарим вас за сотрудничество в рамках нашей корпоративной программы реабилитации!
# BandaStation: code/game/objects/items/cards_ids.dm
you-have-accumulated-out-of-the-points = Вы набрали { $a1 } из { $a2 } очков, необходимых вам, для обретения свободы.
# BandaStation: code/game/objects/items/cards_ids.dm
show-flip-id = Показать/Перевернуть ID
# machine draft
its-currently-under-plainclothes-identit = сейчас под личиной обычной одежды.
# machine draft
flip-it-to-switch-to-the-plainclothes = переверните, чтобы переключиться на гражданскую личность.
# BandaStation: code/game/objects/items/cards_ids.dm
choose-action = Выберите действия
# BandaStation: code/game/objects/items/cards_ids.dm
two-sided-id = Двухсторонняя ID
# BandaStation: code/game/objects/items/cards_ids.dm
flipped = перевёрнуто
# BandaStation: code/game/objects/items/cards_ids.dm
the-id-card-you-were-attempting-to = ID-карта, которую вы сканировали - вне досягаемости.
# BandaStation: code/game/objects/items/cards_ids.dm
id-error-id-card-rejected-your-attempted = Ошибка ID: ID-карта отклонила вашу попытку изменить доступ.
# BandaStation: code/game/objects/items/cards_ids.dm
you-successfully-reset-the-id-card = Вы успешно сбросили настройки ID-карты.
# BandaStation: code/game/objects/items/cards_ids.dm
you-successfully-forge-the-id-card = Вы успешно подделали ID-карту.
# BandaStation: code/game/objects/items/cards_ids.dm
your-account-number-has-been-automatical = Ваш номер счёта был автоматически назначен.
# BandaStation: code/game/objects/items/cards_ids.dm
copy-access = Скопировать доступ
# BandaStation: code/game/objects/items/cards_ids.dm
scan-for-access = Сканировать на доступ
# BandaStation: code/game/objects/items/cards_ids.dm
what-to-change = Что изменить
# BandaStation: code/game/objects/items/cards_ids.dm
cardboard-id = Картонный ID
# BandaStation: code/game/objects/items/cards_ids.dm
what-name-would-you-like-to-put = Какое имя вы хотели бы написать на этой карте?
# BandaStation: code/game/objects/items/cards_ids.dm
cardboard-card-name = Имя на картонной карте
# BandaStation: code/game/objects/items/cards_ids.dm
what-assignment-would-you-like-to-put = Какую должность вы хотели бы написать на этой карте?
# BandaStation: code/game/objects/items/cards_ids.dm
cardboard-card-job-ssignment = Должность на картонной карте
# BandaStation: code/game/objects/items/cards_ids.dm
select-trim-to-apply-to-your-card = Выберите оформление для применения к вашей карте.{"\u000A"}Примечание: Это не предоставит никаких уровней доступа.
# BandaStation: code/game/objects/items/cards_ids.dm
forge-trim = Сброс оформления
# BandaStation: code/game/objects/items/cards_ids.dm
shows-you-2 = { CAPITALIZE($a1) } показывает: { $a2 } { $a3 }.
# BandaStation: code/game/objects/items/cards_ids.dm
you-show-2 = Вы показываете { $a1 }.
# machine draft
s-id-card-2 = ID-карта { $a1 } ({ WORD($a2) })
# BandaStation: code/game/objects/items/cards_ids.dm
you-could-use-a-pen-or-crayon = Вы можете использовать ручку или карандаш, чтобы подделать имя, должность и оформление.
# BandaStation: code/game/objects/items/cards_ids.dm
card-has-no-trim = у карты нет оформления!
# BandaStation: code/game/objects/items/cards_ids.dm
card-has-no-honorific-to-use = карта не имеет почётного звания!
# BandaStation: code/game/objects/items/cards_ids.dm
what-position-do-you-want-your-honorific = На какой должности вы хотите получить звание?
# BandaStation: code/game/objects/items/cards_ids.dm
flair = Специализация!
# BandaStation: code/game/objects/items/cards_ids.dm
honorific-disabled = звание отключено
# BandaStation: code/game/objects/items/cards_ids.dm
what-honorific-do-you-want-to-use = Какое звание хотите использовать?
# BandaStation: code/game/objects/items/cards_ids.dm
flair-2 = Специализация!!!
# BandaStation: code/game/objects/items/cards_ids.dm
honorific-set-display-first-name = звание установлено: показывать имя
# BandaStation: code/game/objects/items/cards_ids.dm
honorific-set-display-last-name = звание установлено: показать фамилию
# BandaStation: code/game/objects/items/cards_ids.dm
honorific-set-start-of-full-name = звание установлено: начало полного имени
# BandaStation: code/game/objects/items/cards_ids.dm
honorific-set-end-of-full-name = звание установлено: конец полного имени
# machine draft
theres-a-holographic-stripe-that-reads-a = Вдоль нижнего края карты идёт голографическая полоса с надписью <b>{ $a1 }</b>.
# machine draft
recolored = перекрашенный
# machine draft
begins-to-swipe-neck-with-it-looks = { CAPITALIZE(CASE($a1, "nom")) } начинает проводить { CASE($a3, "ins") } по своей шее! Похоже, это попытка покончить с собой!
# BandaStation: code/datums/elements/wall_tearer.dm
interrupted = прервано!
# machine draft
scanning-id-card = сканирование ID-карты...
# machine draft
no-ids = нет ID-карт!
# machine draft
ids-synced = ID-карты синхронизированы
# machine draft
modify = Изменить
# machine draft
text-5 = Внутренняя ошибка сервера
# machine draft
recolor-department-or-subdepartment = Перекрасить отдел или подотдел?
# machine draft
recoloring-id = Перекраска ID-карты...
# machine draft
agent-id = ID-карта агента
# machine draft
what-name-would-you-like-to-put-2 = Какое имя указать на этой карте? Оставьте пустым для случайного.
# machine draft
agent-card-name = Имя на карте агента
# machine draft
what-occupation-would-you-like-to-put = Какую должность указать на этой карте?{"\u000A"}Примечание: уровни доступа это не даст.
# machine draft
agent-card-job-assignment = Должность на карте агента
# machine draft
choose-the-ids-age = Выберите возраст для ID-карты
# machine draft
agent-card-age = Возраст на карте агента
# machine draft
activate-wallet-id-spoofing-allowing-thi = Включить подмену ID в бумажнике, чтобы эта карта принудительно занимала видимый слот ID-карты?
# machine draft
wallet-id-spoofing = Подмена ID в бумажнике
# machine draft
retro-identification-card = ретро ID-карта
    .gen = ретро ID-карты
    .dat = ретро ID-карте
    .acc = ретро ID-карту
    .ins = ретро ID-картой
    .pre = ретро ID-карте
    .gender = female
# machine draft
a-card-used-to-provide-id-and = Карта, удостоверяющая личность и определяющая доступ по всей станции.
