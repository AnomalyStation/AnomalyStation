# BandaStation: code/modules/bitrunning/alerts.dm
exit = Выйти
# machine draft
you-invite-to-the-hotel = Вы приглашаете { CASE($a1, "acc") } в отель.
# machine draft
is-not-intelligent-enough-to-understand = { CAPITALIZE(CASE($a1, "nom")) } недостаточно разумен, чтобы понять, как пользоваться этим устройством!
# machine draft
actively-rejects-your-mind-as-the-bluesp = { CAPITALIZE(CASE($a1, "nom")) } активно отвергает ваш разум: окружающая его блюспейс-энергия нарушает ваш телекинез.
# machine draft
what-number-room-will-you-be-checking = В какой номер вы будете заселяться?
# machine draft
room-number = Номер комнаты
# machine draft
is-inviting-you-to-enter-what-number = { CAPITALIZE(CASE($a1, "nom")) } приглашает вас войти в { CASE($a2, "acc") }. В какой номер вы будете заселяться?
# machine draft
you-have-to-check-out-the-first = Сначала нужно выселить первые { $a1 } номеров, прежде чем заселяться в номер с большим числом!
# machine draft
that-is-not-a-valid-room-number = Это недопустимый номер комнаты!
# machine draft
you-too-far-away-from-to-enter = Вы слишком далеко от { CASE($a1, "gen") }, чтобы войти!
# machine draft
you-arent-able-to-activate-anymore = Вы больше не можете активировать { CASE($a1, "acc") }!
# machine draft
is-no-longer-in-your-possession = { CAPITALIZE(CASE($a1, "nom")) } больше не у вас!
# machine draft
is-no-longer-in-the-possession-of = { CAPITALIZE(CASE($a1, "nom")) } больше не у { CASE($a2, "gen") }!
# machine draft
you-try-to-drop-but-its-too = Вы пытаетесь бросить { CASE($a1, "acc") }, но уже поздно! Предмета больше нет у вас в руках! Готовьтесь к непредвиденным последствиям...
# machine draft
you-cant-seem-to-drop-it-must = Вам никак не удаётся бросить { CASE($a1, "acc") }! Должно быть, предмет как-то прилип к руке! Готовьтесь к непредвиденным последствиям...
# machine draft
alt-click-to-look-through-the-peephole = Alt+клик, чтобы посмотреть в глазок.
# machine draft
as-the-sphere-breaks-apart-youre-suddenl = Сфера разваливается, и вас внезапно выбрасывает в глубины космоса!
# machine draft
starts-to-resonate-forcing-it-to-enter = { CAPITALIZE(CASE($a1, "nom")) } начинает резонировать. Попытка засунуть предмет в самого себя вызывает блюспейс-парадокс, который яростно разрывает ваше тело на части.
# machine draft
almost-implodes-in-upon-itself-but-quick = { CAPITALIZE(CASE($a1, "nom")) } почти схлопывается внутрь себя, но тут же отскакивает и улетает в случайную точку космоса!
# machine draft
peek-through = Заглянуть
# machine draft
the-door-seems-to-be-malfunctioning-and = Дверь, похоже, неисправна и не открывается!
# machine draft
hilberts-hotel-would-like-to-remind-you = Отель Гильберта напоминает: мы сделаем всё возможное, чтобы сберечь оставленные вами вещи, но не гарантируем их сохранность в ваше отсутствие, особенно здоровье живых существ. Учитывая это, вы готовы уехать?
# machine draft
drats-your-vision-is-too-poor-to = Проклятье! У вас слишком плохое зрение, чтобы этим пользоваться!
# machine draft
you-peek-through-the-doors-bluespace-pee = Вы заглядываете в блюспейс-глазок двери...
# machine draft
you-move-away-from-the-peephole = Вы отходите от глазка.
# machine draft
its-too-far-away-to-scan = Слишком далеко для сканирования!
# machine draft
currently-occupied-rooms = Занятые сейчас номера:
# machine draft
no-currenty-occupied-rooms = Сейчас нет занятых номеров.
# machine draft
vacated-rooms = Освобождённые номера:
# machine draft
no-vacated-rooms = Освобождённых номеров нет.
# machine draft
hilberts-hotel-room = номер { $a1 } отеля Гильберта
    .gen = номера { $a1 } отеля Гильберта
    .dat = номеру { $a1 } отеля Гильберта
    .acc = номер { $a1 } отеля Гильберта
    .ins = номером { $a1 } отеля Гильберта
    .pre = номере { $a1 } отеля Гильберта
    .gender = male
# machine draft
room-storage = хранилище номера { $a1 }
    .gen = хранилища номера { $a1 }
    .dat = хранилищу номера { $a1 }
    .acc = хранилище номера { $a1 }
    .ins = хранилищем номера { $a1 }
    .pre = хранилище номера { $a1 }
    .gender = neuter
# machine draft
the-door-to-this-hotel-room-the = Дверь в этот номер отеля. Табличка гласит: «Номер { WORD($a1) }». Как ни странно, эта дверь даже не выглядит открывающейся. Зато дверная ручка будто гудит необычной энергией...
# machine draft
text = { WORD($a1) }<br/><span class='info'>{ WORD($a2) }</span>
