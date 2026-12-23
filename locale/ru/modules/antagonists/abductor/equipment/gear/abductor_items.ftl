# BandaStation: code/modules/spells/spell_types/list_target/telepathy.dm
you-hear-a-voice = вы слышите голос
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
stuns-with = { CAPITALIZE(CASE($a1, "nom")) } оглушает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
stuns-you-with = { CAPITALIZE(CASE($a1, "nom")) } оглушает вас с помощью { CASE($a2, "gen") }!
# machine draft
the-mode-is = {" "}Режим: { $a1 }
# machine draft
points-at-head-it-looks-like-going = { CAPITALIZE(CASE($a1, "nom")) } направляет { CASE($a2, "acc") } себе в голову, похоже на попытку самоубийства!
# machine draft
s-breaks-in-a-discharge-of-energy = { CAPITALIZE($a2) } на { CASE($a1, "pre") } ломается в разряде энергии!
# machine draft
no-idea-how-this-works = непонятно, как это работает!
# machine draft
youre-not-trained-to-use-this = Вас не учили этим пользоваться!
# machine draft
you-cant-figure-how-this-works = Вы не можете понять, как это работает!
# machine draft
the-device-is-not-linked-to-console = Устройство не связано с консолью!
# machine draft
you-switch-the-device-to-mode = Вы переключаете устройство в режим { $a1 ->
        [SCAN] СКАНИРОВАНИЯ
        [MARK] МЕТКИ
        [TRANSMISSION] ПЕРЕДАЧИ
        [COMMAND] КОМАНД
       *[other] { $a1 }
    }
# machine draft
you-scan-and-add-to-the-database = Вы сканируете { CASE($a1, "acc") } и добавляете в базу данных.
# machine draft
this-specimen-is-already-marked = Этот образец уже помечен!
# machine draft
you-mark-for-future-retrieval = Вы помечаете { CASE($a1, "acc") } для последующего извлечения.
# machine draft
you-need-to-be-next-to-the = Чтобы подготовить образец к транспортировке, нужно стоять рядом с ним!
# machine draft
you-begin-preparing-for-transport = Вы начинаете готовить { CASE($a1, "acc") } к транспортировке...
# machine draft
you-finish-preparing-for-transport = Вы закончили готовить { CASE($a1, "acc") } к транспортировке.
# machine draft
you-silence-s-radio-devices = Вы заглушаете радиоустройства { CASE($a1, "gen") }.
# machine draft
your-target-does-not-have-an-experimenta = У вашей цели нет экспериментальной железы!
# machine draft
your-targets-gland-is-spent = Железа вашей цели израсходована!
# machine draft
your-target-is-already-under-a-mind = Ваша цель уже под влиянием контроля разума!
# machine draft
enter-the-command-for-your-target-to = Введите команду, которой должна следовать ваша цель. Осталось применений: { $a1 }, длительность: { $a2 }
# machine draft
enter-command = Введите команду
# machine draft
foiled = провал!
# machine draft
your-target-seems-to-have-some-sort = Похоже, у вашей цели какой-то ментальный блок, не дающий отправить сообщение! Кажется, вас перехитрили.
# machine draft
you-send-the-command-to-your-target = Вы отправляете команду цели.
# machine draft
your-target-is-dead = Ваша цель мертва!
# machine draft
message-to-send-to-your-targets-brain = Сообщение для отправки в мозг цели
# machine draft
enter-message = Введите сообщение
# machine draft
you-hear-a-voice-in-your-head = Вы слышите в голове голос: { $a1 }
# machine draft
you-send-the-message-to-your-target = Вы отправляете сообщение цели.
# machine draft
the-specimen-has-some-kind-of-mental = У образца есть какая-то ментальная защита, мешающая усыплению! Кажется, вас перехитрили.
# machine draft
tried-to-induced-sleep-in-with-but = { CAPITALIZE(CASE($a1, "nom")) } пытается усыпить { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, но безуспешно!
# machine draft
you-feel-a-strange-wave-of-heavy = Вы чувствуете, как на вас накатывает странная волна тяжёлой сонливости!
# machine draft
induces-sleep-in-with = { CAPITALIZE(CASE($a1, "nom")) } усыпляет { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
you-suddenly-feel-very-drowsy = Вы внезапно чувствуете сильную сонливость!
# machine draft
the-specimen-has-some-kind-of-mental-2 = У подопытного есть некая ментальная защита, полностью блокирующая наши методы усыпления! Похоже, вас переиграли.
# machine draft
tried-to-induce-sleep-in-with-but = { CAPITALIZE(CASE($a1, "nom")) } пытается усыпить { CASE($a2, "acc") } { CASE($a3, "ins") }, но безуспешно!
# machine draft
any-sense-of-drowsiness-is-quickly-dimin = Всякая сонливость быстро проходит!
# machine draft
sleep-inducement-works-fully-only-on-stu = Усыпление в полную силу действует только на оглушённых подопытных!{" "}
# machine draft
tried-to-induce-sleep-in-with = { CAPITALIZE(CASE($a1, "nom")) } пытается усыпить { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
you-suddenly-feel-drowsy = Вы внезапно чувствуете сонливость!
# machine draft
begins-restraining-with = { CAPITALIZE(CASE($a1, "nom")) } начинает связывать { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
begins-shaping-an-energy-field-around-yo = { CAPITALIZE(CASE($a1, "nom")) } начинает формировать энергетическое поле вокруг ваших рук!
# machine draft
you-restrain = Вы связываете { CASE($a1, "acc") }.
# machine draft
you-fail-to-restrain = Вам не удаётся связать { CASE($a1, "acc") }.
# machine draft
doesnt-have-two-hands = У { CASE($a1, "gen") } нет двух рук...
# machine draft
probes-with = { CAPITALIZE(CASE($a1, "nom")) } зондирует { CASE($a2, "acc") } { CASE($a3, "ins") }!
# machine draft
probes-you = { CAPITALIZE(CASE($a1, "nom")) } зондирует вас!
# machine draft
unknown-species = Неизвестный вид
# machine draft
species-unsuitable-for-experiments = Вид не подходит для экспериментов.
# machine draft
changeling-lifeform = Форма жизни генокрада
# machine draft
experimental-gland-detected = Обнаружена экспериментальная железа!
# machine draft
subject-suitable-for-experiments = Объект пригоден для экспериментов.
# machine draft
subject-unsuitable-for-experiments = Объект непригоден для экспериментов.
# machine draft
probing-result = Результат зондирования:
# machine draft
the-baton-is-in-stun-mode = Дубинка в режиме оглушения.
# machine draft
the-baton-is-in-sleep-inducement-mode = Дубинка в режиме усыпления.
# machine draft
the-baton-is-in-restraining-mode = Дубинка в режиме связывания.
# machine draft
the-baton-is-in-probing-mode = Дубинка в режиме зондирования.
# machine draft
places-down-and-activates-it = { CAPITALIZE(CASE($a1, "nom")) } ставит { CASE($a2, "acc") } на пол и активирует.
# machine draft
you-place-down-and-activate-it = Вы ставите { CASE($a1, "acc") } на пол и активируете.
# machine draft
warps-on-top-of-the-beacon = { CAPITALIZE(CASE($a1, "nom")) } телепортируется на маяк!
# machine draft
hacking-toolset-selected = выбран набор инструментов для взлома
# machine draft
medical-toolset-selected = выбран набор медицинских инструментов
# machine draft
you-switch-the-baton-to-mode = Вы переключаете дубинку в режим { $a1 ->
         [stunning] оглушения
         [restraining] связывания
         [probing] зондирования
        *[other] усыпления
    }.
