# BandaStation: code/modules/mob/living/carbon/human/human_helpers.dm
fingers-are-too-big = слишком большие пальцы!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
cant-stun-yet = нельзя пока оглушить!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
accidentally-hits-self-over-the-head-wit = { CAPITALIZE(CASE($a1, "nom")) } случайно бьёт себя по голове { CASE($a3, "ins") }! Что за придурок!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-accidentally-hit-yourself-over-the-h = Вы случайно бьёте себя по голове { CASE($a1, "ins") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
knocks-down-with = { CAPITALIZE(CASE($a1, "nom")) } сбивает { CASE($a2, "acc") } с ног с помощью { CASE($a3, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
knocks-you-down-with = { CAPITALIZE(CASE($a1, "nom")) } сбивает вас с ног с помощью { CASE($a2, "gen") }!
# machine draft
pulses-s-sensors-with-the-baton = { CAPITALIZE(CASE($a1, "nom")) } воздействует импульсом дубинки на датчики { CASE($a2, "gen") }!
# machine draft
you-pulse-s-sensors-with-the-baton = Вы импульсом дубинки воздействуете на датчики { CASE($a1, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
tries-to-knock-down-with-and-predictably = { CAPITALIZE(CASE($a1, "nom")) } пытается сбить { CASE($a2, "acc") } с ног с помощью { CASE($a3, "gen") }, и предсказуемо терпит неудачу!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
tries-to-knock-you-down-with = { CAPITALIZE(CASE($a1, "nom")) } пытается... сбить вас с помощью { CASE($a2, "gen") }?
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
stuffs-up-nose-and-presses-the-extend = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") } себе в нос и нажимает кнопку 'вытянуть'! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается очистить свой разум.
# machine draft
you-can-to-learn-a-little-more = Вы можете { $a1 }, чтобы узнать немного больше о { CASE($a2, "pre") }.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
look-closer = осмотреть поближе
# machine draft
the-contract-acquisition-device-sometime = Устройство получения контрактов (иногда называемое CAD в шифрованной переписке) - наиболее часто встречающийся образец оружия Cybersun Industries. По назначению сходное с собственным Устройством безопасного задержания Нанотрейзен, дубинка способна вызывать быстрое нарушение работы ЦНС у цели, делая её беспомощной. Она также служит эффективной дубиной, как и электрошоковая дубинка. Для удобства скрытого ношения дубинка может телескопически складываться и быстро разворачиваться нажатием спуска.<br><br>Дубинка контрактника известна в связи с контрактниками - элитными полевыми агентами Cybersun, посылаемыми похищать и вывозить ценный вражеский персонал для допроса. Любой, у кого может оказаться засекреченная или чувствительная информация о Нанотрейзен, может стать целью Cybersun. Компания неустанно использует контрактников для поиска уязвимостей Нанотрейзен, начиная с её сотрудников.
# machine draft
the-secure-apprehension-device-sometimes = Устройство безопасного задержания (иногда называемое SAD в учебных пособиях офицеров) - нечестивый союз булавы и электрошокера для скота. Предназначенное, чтобы останавливать преступников на месте, сотрудники безопасности Нанотрейзен редко бывают без верной электрошоковой дубинки. Если, конечно, не потеряли её где-нибудь.<br><br>Обученная принципу «сначала дубинка, потом допрос», служба безопасности Нанотрейзен давно заработала неоднозначную репутацию. Устройство способно быстро отключать центральную нервную систему преступника всего несколькими прямыми применениями проводящей ударной головки.<br><br>Правоохранительные органы ТерраГов избегают принятия электрошоковых дубинок из-за различных этических дилемм, связанных с их применением. Исследования показали многочисленные долгосрочные физические и психические последствия от удара человеческим электрошокером. Правозащитные группы протестуют против распространения электрошоковых дубинок как инструмента полиции, считая их «бесчеловечными» и «авторитарными». Нанотрейзен же не испытывает подобных сомнений, применяя электрошоковые дубинки как меру принуждения на всех своих станциях и объектах против собственных непокорных сотрудников.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
is-shoving-down-their-throat-it-looks = { CAPITALIZE(CASE($a1, "nom")) } заталкивает { CASE($a2, "acc") } себе в горло! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
is-charged = Батарея { CASE($a1, "gen") } заряжена на { $a2 }%.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
does-not-have-a-power-source-installed = { CAPITALIZE(CASE($a1, "nom")) } не имеет установленного источника питания.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
already-has-a-cell = { CAPITALIZE(CASE($a1, "nom")) } уже имеет батарею!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
requires-a-higher-capacity-cell = { CAPITALIZE(CASE($a1, "nom")) } нуждается в более емкой батарее.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-install-a-cell-in = Вы вставляете батарею в { CAPITALIZE(CASE($a1, "acc")) }.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-remove-the-cell-from = Вы вынимаете батарею из { CASE($a1, "gen") }.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
turned-on = включение
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
no-power-source = нет источника питания!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
out-of-charge = не хватает заряда!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
turned-off = выключение
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
prods-with-luckily-it-was-off = { CAPITALIZE(CASE($a1, "nom")) } тыкает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }. К счастью, оно было выключено.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
prods-you-with-luckily-it-was-off = { CAPITALIZE(CASE($a1, "nom")) } тыкает вас с помощью { CASE($a2, "gen") }. К счастью, оно было выключено.
# machine draft
your-muscles-seize-making-you-collapse = Ваши мышцы сводит судорогой, и вы падаете{ $a1 }
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
stuns-with = { CAPITALIZE(CASE($a1, "nom")) } оглушает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
stuns-you-with = { CAPITALIZE(CASE($a1, "nom")) } оглушает вас с помощью { CASE($a2, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
tries-to-stun-with-and-predictably-fails = { CAPITALIZE(CASE($a1, "nom")) } пытается оглушить { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, и предсказуемо терпит неудачу!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
tries-to-stun-you-with = { CAPITALIZE(CASE($a1, "nom")) } пытается... оглушить вас с помощью { CASE($a2, "gen") }?
# machine draft
this-prod-is-already-improved = Эта дубинка уже улучшена!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-dont-think-will-do-anything-to = Вы не думаете, что { $a1 } способен хоть как-то улучшить { CASE($a2, "acc") }.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
you-place-firmly-into = Вы крепко вставляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
suddenly-appears-in-s-hand = { CAPITALIZE(CASE($a1, "nom")) } внезапно появляется в руке { CASE($a2, "gen") }!
# BandaStation: code/game/objects/items/weaponry/melee/baton.dm
suddenly-appears = { CAPITALIZE(CASE($a1, "nom")) } внезапно появляется!
# machine draft
is-putting-the-live-in-mouth-it = { CAPITALIZE(CASE($a1, "nom")) } засовывает в рот включённый предмет «{ $a2 }»! Похоже на попытку самоубийства!
# machine draft
you-cant-put-the-crystal-onto-the = Нельзя установить кристалл на оглушающий прут, пока в нём стоит батарея!
# machine draft
attack = Атаковать
# machine draft
but-your-body-quickly-recovers = , но ваше тело быстро приходит в себя...
