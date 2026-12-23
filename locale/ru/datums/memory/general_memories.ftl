# machine draft
the-of-by = { CAPITALIZE(CASE($a1, "nom")) } { CASE($a2, "gen") } от { CASE($a3, "gen") }.
# machine draft
carefully-performing-on = { CAPITALIZE(CASE($a1, "nom")) } аккуратно выполняет { CASE($a2, "acc") } на { CASE($a3, "pre") }
# machine draft
using-a-bone-saw-on = { CAPITALIZE(CASE($a1, "nom")) } использует костную пилу на { CASE($a2, "pre") }
# machine draft
being-operated-on-by = { CAPITALIZE(CASE($a1, "nom")) } оперирует { CASE($a2, "nom") }
# machine draft
after-finishing = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } после завершения { CASE($a3, "gen") }.
# machine draft
as-a-blood-splatter-lands-on-s = { CAPITALIZE($a1) } { $a2 }, когда брызги крови попадают на лицо { CASE($a3, "gen") }.
# machine draft
as-the-continues = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, пока { CASE($a3, "nom") } продолжается.
# machine draft
as-they-pick-apart = { CAPITALIZE($a1) } { $a2 }, разбирая { CASE($a3, "acc") }.
# machine draft
as-they-tear-into = { CAPITALIZE($a1) } { $a2 }, вгрызаясь в { CASE($a3, "acc") }.
# machine draft
the-arming-of-by = Взведение { CASE($a1, "gen") } { CASE($a2, "ins") }
# machine draft
pressing-an-ominous-button-causing-to-be = { CAPITALIZE(CASE($a1, "nom")) } нажимает зловещую кнопку, из-за чего { CAPITALIZE(CASE($a2, "nom")) } начинает пищать
# machine draft
slapping-down = { CAPITALIZE(CASE($a1, "nom")) } шлёпает { CASE($a2, "acc") }
# machine draft
being-armed-by = { CAPITALIZE(CASE($a1, "nom")) } взводится { CASE($a2, "ins") }
# machine draft
and-begins-to-walk-away-from-it = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } и начинает уходить от этого.
# machine draft
as-it-begins-to-tick = { CAPITALIZE($a1) } { $a2 }, когда он начинает тикать.
# machine draft
with-it-winding-down = { CAPITALIZE($a1) } { $a2 }, пока он замедляется.
# machine draft
beep-beep = бип... бип... { $a1 } { $a2 }.
# machine draft
feels-too-cool-to-look-at = слишком крут, чтобы смотреть на { CASE($a1, "acc") }
# machine draft
the-between-and = { CAPITALIZE(CASE($a1, "nom")) } между { CASE($a2, "ins") } и { CASE($a3, "ins") }.
# machine draft
and-having-a-legendary = { CAPITALIZE(CASE($a1, "nom")) } и { $a2 } устраивают легендарный { CASE($a3, "acc") }
# machine draft
giving-a = { CAPITALIZE(CASE($a1, "nom")) } даёт { CASE($a2, "dat") } { CASE($a3, "acc") }
# machine draft
and-giving-each-other-a = { CAPITALIZE(CASE($a1, "nom")) } и { CAPITALIZE(CASE($a2, "nom")) } обмениваются { CASE($a3, "ins") }
# machine draft
as-the-connects = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда { CASE($a3, "nom") } подключается.
# machine draft
at-all-the-compatriotism-going-on = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } при виде царящего вокруг патриотизма.
# machine draft
what-a = Что за { $a1 }! { $a2 } { $a3 }.
# machine draft
wow = Вау! { $a1 } { $a2 }!
# machine draft
the-borging-of = Борговство { CASE($a1, "gen") }.
# machine draft
having-their-brain-put-into-a-robot = { CAPITALIZE(CASE($a1, "nom")) } помещают мозг в робота
# machine draft
getting-turned-into-a-bucket-of-bolts = { CAPITALIZE(CASE($a1, "nom")) } превращается в груду металлолома
# machine draft
the-death-of = Смерть { CASE($a1, "gen") }.
# machine draft
having-perished = { CAPITALIZE(CASE($a1, "nom")) } погиб{ GENDER($a1) ->
       *[male] {""}
        [female] ла
        [neuter] ло
        [plural] ли
    }
# machine draft
s-heart-stopping = остановка сердца { CASE($a1, "gen") }
# machine draft
the-death-of-2 = смерть { CASE($a1, "gen") }
# machine draft
the-creaming-of = Облитие кремом { CASE($a1, "gen") }.
# machine draft
s-face-being-covered-in-cream = Лицо { CASE($a1, "gen") } покрыто кремом
# machine draft
getting-cream-pied = { CAPITALIZE(CASE($a1, "nom")) } получает тортом в лицо
# machine draft
as-the-cream-drips-off-their-face = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, пока сливки стекают с лица
# machine draft
because-of-their-now-expanded-laundry-ta = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } из-за возросшего объёма стирки.
# machine draft
as-they-lick-off-some-of-the = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, слизывая часть пирога
# machine draft
the-inking-of = Нанесение татуировки { CASE($a1, "gen") }.
# machine draft
s-face-being-covered-in-squid-ink = Лицо { CASE($a1, "gen") } покрыто чернилами кальмара
# machine draft
getting-squid-inked = { CAPITALIZE(CASE($a1, "nom")) } забрызган{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } чернилами кальмара
# machine draft
as-ink-drips-off-their-face = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда чернила стекают с лица
# machine draft
as-they-wipe-the-ink-off-their = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, стирая чернила с лица.
# machine draft
the-slipping-of = Поскальзывание { CASE($a1, "gen") }.
# machine draft
not-being-able-to-keep-standing-when = { CAPITALIZE(CASE($a1, "nom")) } не может удержаться на ногах перед лицом { CASE($a2, "gen") }
# machine draft
tumbling-right-over = { CAPITALIZE(CASE($a1, "nom")) } кувырком катится через { CASE($a2, "acc") }
# machine draft
which-took-down-a-notch = { CAPITALIZE(CASE($a1, "nom")) }, что сбило { CASE($a2, "acc") } на ступеньку ниже
# machine draft
as-they-crawl-up-from-the-ground = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, поднимаясь с земли.
# machine draft
while-on-the-ground = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, лёжа на земле.
# machine draft
doesnt-even-want-to-get-up-and = даже не хочет вставать и выглядит подавленным
# machine draft
the = { $a1 }{ $a2 } { $a3 }
# machine draft
perilous = опасный{" "}
# machine draft
wet = мокрый
# machine draft
lubed = смазан
# machine draft
slippery = скользкий
# machine draft
cold = холодный
# machine draft
s-spaghetti-blunder = Спагетти-промах { CASE($a1, "gen") }.
# machine draft
s-spaghetti-pouring-out-of-their-pockets = Спагетти { CASE($a1, "gen") } высыпаются из карманов
# machine draft
s-pockets-not-being-able-to-contain = Карманы { CASE($a1, "gen") } не в силах вместить их спагетти
# machine draft
as-the-spaghetti-poured-out = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда спагетти высыпались.
# machine draft
as-they-try-to-pick-up-the = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, пытаясь подобрать остатки.
# machine draft
the-kiss-blown-to = воздушный поцелуй для { CASE($a1, "gen") }
# machine draft
s-receiving-a-blown-kiss-from = { CAPITALIZE(CASE($a1, "nom")) } получает воздушный поцелуй от { CASE($a2, "gen") }
# machine draft
blowing-a-kiss-to = { CAPITALIZE(CASE($a1, "nom")) } посылает воздушный поцелуй { CASE($a2, "dat") }
# machine draft
as-the-kiss-lands-on-their-cheek = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда поцелуй попадает в щёку.
# machine draft
as-it-happen = { CAPITALIZE($a1) } { $a2 } как это произошло.
# machine draft
a-delicious-ate = Вкусный { $a1 } { $a2 } съел
# machine draft
changing-s-outlook-on-food = { CAPITALIZE(CASE($a1, "nom")) } меняет отношение { CASE($a2, "gen") } к еде
# machine draft
is-leaving-round-and-full = { CAPITALIZE(CASE($a1, "nom")) } покидает { CASE($a2, "acc") } круглым и полным
# machine draft
leaving-a-long-lasting-impression-on = { CAPITALIZE(CASE($a1, "nom")) } оставляет долгое впечатление на { CASE($a2, "pre") }
# machine draft
enjoying-an-incredibly-good = { CAPITALIZE(CASE($a1, "nom")) } наслаждается невероятно вкусным { CASE($a2, "ins") }
# machine draft
producing-a-slice-of-life-anime-reaction = { CAPITALIZE(CASE($a1, "nom")) } реагирует как в аниме о повседневности на поедание { CASE($a2, "gen") }
# machine draft
as-they-take-another-bite = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, откусывая ещё кусок.
# machine draft
a-delicious-consumed = съеден вкусный { $a1 } { $a2 }
# machine draft
changing-s-outlook-on-classy-drinking = { CAPITALIZE(CASE($a1, "nom")) } меняет взгляд { CASE($a2, "gen") } на классическое распитие напитков
# machine draft
slurping-some-tasty = { CAPITALIZE(CASE($a1, "nom")) } хлебает вкусный { CASE($a2, "acc") }
# machine draft
as-they-take-another-sip = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, делая ещё глоток.
# machine draft
the-burning-of = Сожжение { CASE($a1, "gen") }.
# machine draft
bursting-into-flames = { CAPITALIZE(CASE($a1, "nom")) } вспыхивает пламенем
# machine draft
turning-into-a-human-torch = { CAPITALIZE(CASE($a1, "nom")) } превращается в живой факел
# machine draft
the-fire-that-engulfed = огонь, поглотивший { CASE($a1, "acc") }
# machine draft
as-their-skin-melts = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, пока их кожа плавится.
# machine draft
the-loss-of-s = Потеря { CASE($a1, "gen") } { CASE($a2, "gen") }.
# machine draft
becoming-eligible-for-handicapped-parkin = { $a1 } получает право на парковку для инвалидов
# machine draft
s-being-shot-into-the-abyss = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } выстреливают в бездну
# machine draft
s-flinging-away = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } улетает прочь
# machine draft
after-losing = { CAPITALIZE($a1) } { $a2 } после потери { CASE($a3, "gen") }.
# machine draft
without = Без { CASE($a1, "gen") } { $a2 } { $a3 }.
# machine draft
honoring-the-stations-pet = в честь { CASE($a1, "gen") }, питомца станции
# machine draft
s-funeral-which-is-attended-by-a = Похороны { CASE($a1, "gen") }, на которых присутствует группа членов экипажа
# machine draft
a-shallow-hole-with-inside = неглубокая яма, внутри { CASE($a1, "gen") }
# machine draft
without-2 = { CAPITALIZE($a1) } { $a2 } без { CASE($a3, "gen") }.
# machine draft
the-revolution-of-by = Вращение { CASE($a1, "gen") } — { CASE($a2, "ins") }.
# machine draft
a-flag-waving-above-a-pile-of = флаг, развевающийся над грудой трупов, над которой стоит { $a1 }
# machine draft
a-poster-that-says-with-a-cross = плакат с надписью { $a1 } и крестом, возвещающий новую эру
# machine draft
a-statue-of-the-former-captain-toppled = статуя бывшего капитана опрокинута, рядом с ней стоит { $a1 }
# machine draft
at-the-fall-of = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } при падении { CASE($a3, "gen") }.
# machine draft
at-the-idea-of-the-new-era = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } при мысли о новой эре.
# machine draft
the-defeat-of-at-the-hands-of = Поражение { CASE($a1, "gen") } от рук революции
# machine draft
fleeing-in-shame-due-to-the-success = { CAPITALIZE(CASE($a1, "nom")) } в стыде бежит от { CASE($a2, "gen") } из-за успеха революции
# machine draft
looking-at-a-camera-feed-of-rampaging = { CAPITALIZE(CASE($a1, "nom")) } смотрит на трансляцию с камеры о бушующих революционерах
# machine draft
a-poster-with-s-face-stratched-out = плакат с зачёркнутым лицом { CASE($a1, "gen") }
# machine draft
at-their-defeat = { CAPITALIZE($a1) } { $a2 } из-за своего поражения.
# machine draft
the-defeat-of-at-the-hands-of-2 = Поражение { CASE($a1, "gen") } от рук Нанотрейзен
# machine draft
the-end-of-s-glorious-revolution = Конец славной революции { CASE($a1, "gen") }
# machine draft
fleeing-in-shame-due-to-the-failure = { CAPITALIZE(CASE($a1, "nom")) } в стыде бежит от { CASE($a2, "gen") } из-за провала своей революции
# machine draft
over-the-defeat-of-the-revolution-by = { CAPITALIZE($a1) } { $a2 } из-за поражения революции от рук Нанотрейзен.
# machine draft
the-success-of-and-nanotrasen-over-the = Успех { CASE($a1, "gen") } и Нанотрейзен над ненавистной революцией
# machine draft
dusting-off-their-hands-in-victory-over = { CAPITALIZE(CASE($a1, "nom")) } отряхивает руки в победе над революцией
# machine draft
the-award-ceremony-of-to = Церемония награждения { CASE($a1, "gen") } { CASE($a2, "dat") }.
# machine draft
accepting-a-inscribed-with-from = { $a1 } принимает { CASE($a2, "acc") } с надписью «{ $a3 }» от { CASE($a4, "gen") }
# machine draft
receiving-a-with-the-inscription = { CAPITALIZE(CASE($a1, "nom")) } получает { CASE($a2, "acc") } с надписью "{ $a3 }"
# machine draft
a-with-the-inscription-being-awarded-to = { CAPITALIZE(CASE($a1, "nom")) } с надписью «{ $a2 }», вручаемый { CASE($a3, "dat") } от { CASE($a4, "gen") }
# machine draft
as-they-receive-their-medal = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, получая свою медаль.
# machine draft
with-their-newly-received-award = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } с только что полученной наградой.
# machine draft
the-slaughter-of = Убийство { CASE($a1, "gen") }.
# machine draft
performing-the-final-strike-on-taking-it = { CAPITALIZE(CASE($a1, "nom")) } наносит последний удар по { CASE($a2, "dat") }, сражая { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    }
# machine draft
standing-with-the-head-of-in-their = { CAPITALIZE(CASE($a1, "nom")) } стоит с головой { CASE($a2, "gen") } в руке
# machine draft
the-killing-of-the-dangerous-megafauna-b = убийство { CASE($a1, "gen") }, опасной мегафауны, { CASE($a2, "ins") }
# machine draft
as-the-blood-lust-fades-from-their = { CAPITALIZE($a1) } { $a2 }, когда жажда крови угасает в их глазах.
# machine draft
as-they-search-the-corpse-for-valuables = { CAPITALIZE($a1) } { $a2 }, обыскивая труп в поисках ценностей.
# machine draft
being-held-at-gunpoint = { CAPITALIZE(CASE($a1, "nom")) } держат на прицеле.
# machine draft
with-pressed-to-their-skull-by = { CAPITALIZE(CASE($a3, "nom")) } прижимает { CASE($a2, "acc") } к черепу { CASE($a1, "gen") }
# machine draft
whipping-out-and-pointing-it-at = { CAPITALIZE(CASE($a1, "nom")) } выхватывает { CASE($a2, "acc") } и направляет на { CASE($a3, "acc") }
# machine draft
as-they-are-faced-with-the-situation = { CAPITALIZE($a1) } { $a2 }, столкнувшись с этой ситуацией.
# machine draft
as-they-stare-down-s-barrel = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, глядя в ствол { CASE($a3, "gen") }.
# machine draft
winning-it-big = { CAPITALIZE(CASE($a1, "nom")) } срывает куш.
# machine draft
hits-s-lever-with-money-symbols-in = { CAPITALIZE(CASE($a1, "nom")) } дёргает рычаг { CASE($a2, "gen") } со знаками доллара в глазах.
# machine draft
plays-a-jingle-as-pulls-the-lever = { CAPITALIZE(CASE($a1, "nom")) } играет мелодию, пока { CAPITALIZE(CASE($a2, "nom")) } дёргает рычаг.
# machine draft
as-they-collect-the-money-from-the = { CAPITALIZE($a1) } { $a2 }, забирая деньги из { CASE($a3, "gen") }.
# machine draft
as-starts-spitting-out-money-with-a = { CAPITALIZE($a1) } { $a2 }, пока { CAPITALIZE(CASE($a3, "nom")) } с рёвом выплёвывает деньги.
# machine draft
exploding-into-bits = { CAPITALIZE(CASE($a1, "nom")) } разлетается на куски.
# machine draft
exploding-into-little-fleshy-bits = { CAPITALIZE(CASE($a1, "nom")) } взрывается на мелкие кусочки плоти
# machine draft
becoming-flesh-paste-in-the-blink-of = { $a1 } превращается в мясную кашу в мгновение ока
# machine draft
being-crushed-by = { CAPITALIZE(CASE($a1, "nom")) } давится { CASE($a2, "ins") }.
# machine draft
being-crushed-by-the = { CAPITALIZE(CASE($a1, "nom")) } давится { CASE($a2, "ins") }
# machine draft
the-that-crashed-on-top-of = { CASE($a1, "nom") }, разбившийся над { CASE($a2, "ins") }
# machine draft
the-fall-of-onto = падение { CASE($a1, "gen") } на { CASE($a2, "acc") }
# machine draft
as-they-lie-under-the-machine = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, лёжа под машиной.
# machine draft
as-a-goodie-falls-out-of-the = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда из { CASE($a3, "gen") } выпадает гостинец.
# machine draft
the-dusting-of-by-the = Распыление { CASE($a1, "gen") } с помощью { CASE($a2, "gen") }.
# machine draft
turning-into-a-pile-of-bones-after = { CAPITALIZE(CASE($a1, "nom")) } превращается в кучу костей, коснувшись { CASE($a2, "gen") }
# machine draft
the-turning-into-ash = { CAPITALIZE(CASE($a1, "nom")) } обращает { CASE($a2, "acc") } в пепел
# machine draft
as-they-faded-way = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда они исчезли.
# machine draft
as-they-are-reduced-to-atoms = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, распадаясь на атомы.
# machine draft
no-one = никого
# machine draft
the-of-with = { CAPITALIZE($a1) } у { CASE($a2, "gen") } с { CASE($a3, "ins") }.
# machine draft
waiting-for-to-start-the = { CAPITALIZE(CASE($a1, "nom")) } ждёт, пока { CASE($a2, "nom") } запустит { CASE($a3, "acc") }
# machine draft
the-has-been-setup-by = { CAPITALIZE(CASE($a1, "nom")) } установлен{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }: { CASE($a2, "ins") }
# machine draft
starts-shuffling-the-deck-for-the = { CAPITALIZE(CASE($a1, "nom")) } начинает тасовать колоду { CASE($a2, "gen") }
# machine draft
as-they-hold-the-for-the = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, держа { CASE($a3, "acc") } для { CASE($a4, "gen") }.
# machine draft
as-they-pickup-the = { CAPITALIZE($a1) } { $a2 }, поднимая { CASE($a3, "acc") }.
# machine draft
as-they-put-down-the = { CAPITALIZE($a1) } { $a2 }, когда кладёт { CASE($a3, "acc") }.
# machine draft
tricking-into-playing-52-pickup-with = { CAPITALIZE(CASE($a1, "nom")) } обманом заставляет { CASE($a2, "acc") } играть в 52 карты с { CASE($a3, "ins") }.
# machine draft
tossing-the-at-spilling-cards-all-over = { CAPITALIZE(CASE($a1, "nom")) } швыряет { CASE($a2, "acc") } в { CASE($a3, "acc") }, рассыпая карты по полу
# machine draft
a-thrown-by-splatters-across-face = { CAPITALIZE(CASE($a1, "nom")) }, брошенный { CASE($a2, "ins") }, размазывается по лицу
# machine draft
as-they-taunt = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, дразня { CASE($a3, "acc") }.
# machine draft
as-they-shamefully-pickup-the-cards = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, стыдливо подбирая карты.
# machine draft
playing-a-game-of-russian-roulette = { CAPITALIZE(CASE($a1, "nom")) } играет в русскую рулетку.
# machine draft
aiming-at-their-right-before-they-pull = { CAPITALIZE(CASE($a1, "nom")) } целится в свою { CASE($a2, "acc") } прямо перед тем, как нажать на спуск.
# machine draft
the-revolver-has-rounds-loaded-in-the = В барабане револьвера заряжено { $a1 } { $a1 ->
        [one] патрон
       *[few] патрона
        [many] патронов
    }.
# machine draft
is-gambling-their-life-as-they-spin = { CAPITALIZE(CASE($a1, "nom")) } играет со своей жизнью, крутя барабан револьвера.
# machine draft
as-they-the-deadly-game-of-roulette = { CAPITALIZE($a1) } { $a2 }, когда { $a3 } смертельную игру в рулетку.
# machine draft
absorbing-boundless-knowledge-through-el = { CAPITALIZE(CASE($a1, "nom")) } поглощает безграничные знания через мистические исследования.
# machine draft
laying-out-a-circle-of-green-tar = { CAPITALIZE(CASE($a1, "nom")) } выкладывает круг из зелёной смолы и свечей
# machine draft
multiple-books-around-flipping-open = вокруг { CASE($a1, "gen") } раскрываются несколько книг
# machine draft
green-and-purple-energy-surrounding = зелёная и фиолетовая энергия окружает { CASE($a1, "acc") }
# machine draft
eyes-wide-open-and-unblinking-reading-a = { CAPITALIZE(CASE($a1, "nom")) } с широко раскрытыми немигающими глазами читает странную книгу
# machine draft
a-pile-of-gore-and-viscera-on = куча кровавых ошмётков и внутренностей на сложной на вид руне
# machine draft
a-wide-strange-looking-circle-with-sketc = широкий странный круг, который рисует { CAPITALIZE(CASE($a1, "nom")) }
# machine draft
as-their-hand-glows-with-power = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, пока рука светится силой.
# machine draft
cackling-madly = безумно хохочет
# machine draft
staring-blankly-with-a-wide-grin = пялится пустым взглядом с широкой улыбкой
# machine draft
cackling-insanely = безумно хохочет
# machine draft
failing-to-defuse = { CAPITALIZE(CASE($a1, "nom")) } не удаётся обезвредить { CASE($a2, "acc") }.
# machine draft
cutting-the-wrong-wire-on = { CAPITALIZE(CASE($a1, "nom")) } перерезает не тот провод на { CASE($a2, "pre") }
# machine draft
the-clock-on-suddenly-jumping-to-0 = Часы на { CASE($a1, "pre") } вдруг прыгают до 0 секунд
# machine draft
as-they-snip-a-wire-on = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, перекусывая провод на { CASE($a3, "pre") }.
# machine draft
successfully-defusing = { CAPITALIZE(CASE($a1, "nom")) } успешно обезвреживает { CASE($a2, "acc") }.
# machine draft
cutting-the-right-wire-on = { CAPITALIZE(CASE($a1, "nom")) } перерезает нужный провод на { CASE($a2, "pre") }
# machine draft
the-clock-on-stopping-at = Часы на { CASE($a1, "pre") } останавливаются на { $a2 }
# machine draft
gentlemanly-helping-up = { CAPITALIZE(CASE($a1, "nom")) } по-джентльменски помогает подняться { CASE($a2, "dat") }.
# machine draft
helping-up = { CAPITALIZE(CASE($a1, "nom")) } помогает { CASE($a2, "dat") } встать
# machine draft
taking-the-hand-offered-graciously-by-to = { CAPITALIZE(CASE($a1, "nom")) } берёт любезно протянутую { CASE($a2, "ins") } руку, чтобы встать
# machine draft
catching-an-absolute-honker = { CAPITALIZE(CASE($a1, "nom")) } ловит абсолютный хонк.
# machine draft
caught-a = { CAPITALIZE(CASE($a1, "nom")) } поймал{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { CASE($a2, "acc") }.
# machine draft
reels-in-the-line = { CAPITALIZE(CASE($a1, "nom")) } сматывает леску
# machine draft
s-eye-glints-and-they-begin-reeling = Глаз { CASE($a1, "gen") } блестит, и { GENDER($a1) ->
       *[male] он начинает
        [female] она начинает
        [neuter] оно начинает
        [plural] они начинают
    } шататься
# machine draft
in-a-fishing-trance-catches-something = в рыбацком трансе { CAPITALIZE(CASE($a1, "nom")) } что-то вылавливает
# machine draft
begins-battle-with-a-fish = { CAPITALIZE(CASE($a1, "nom")) } начинает бой с рыбой
# machine draft
a-whole-lot-of-fishing-going-on = на рыбалке полно народу
# machine draft
as-a-flies-out-of-the-water = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, когда { CAPITALIZE(CASE($a3, "nom")) } вылетает из воды!
# machine draft
as-they-catch-a = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, поймав { CASE($a3, "acc") }!
# machine draft
as-they-pose-holding-a = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, позируя с { CASE($a3, "ins") } в руках!
# machine draft
partakes-in-therapy-fishing = занимается рыболовной терапией
# machine draft
infusing-with-a = { CAPITALIZE(CASE($a1, "nom")) } насыщается: { CASE($a2, "ins") }.
# machine draft
infusing-a-into-themselves = { CAPITALIZE(CASE($a1, "nom")) } вводит в себя { CASE($a2, "acc") }.
# machine draft
enters-a-creepy-dna-machine = { CAPITALIZE(CASE($a1, "nom")) } входит в жуткую ДНК-машину
# machine draft
s-partakes-in-some-mad-science = { CAPITALIZE(CASE($a1, "nom")) } занимается безумной наукой
# machine draft
the-dna-infuser-closes-with-inside = ДНК-инфузер закрывается, и внутри оказывается { $a1 }
# machine draft
a-is-in-the-infusion-slot = { CAPITALIZE(CASE($a1, "nom")) } в слоте для вливания
# machine draft
as-they-infuse-with-a = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } с { CASE($a3, "ins") }, которым они насыщаются!
# machine draft
as-they-become-one-the = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, сливаясь воедино с { CASE($a3, "ins") }.
# machine draft
as-their-dna-has-folded-into-it = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, так как в { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } ДНК вплетено: { $a3 }.
# machine draft
becomes-more-as-they-infuse-with-a = { CAPITALIZE(CASE($a1, "nom")) } становится более { $a2 }, когда вливается в { CASE($a3, "acc") }!
# machine draft
becomes-more-as-they-become-one-the = { CAPITALIZE(CASE($a1, "nom")) } становится более { $a2 }, когда становится единым с { CASE($a3, "ins") }.
# machine draft
endures-the-pain-for-science = терпит боль ради науки
# machine draft
confidently-winces-through-the-pain = уверенно морщится от боли
# machine draft
screams-with-pain = кричит от боли
# machine draft
begins-to-have-second-thoughts = начинает сомневаться
# machine draft
bitterly-rejects-their-humanity = горько отвергает свою человечность
# machine draft
is-converted-into-a-revolutionary-by = { CAPITALIZE(CASE($a1, "nom")) } становится революционером по воле { CASE($a2, "gen") }
# machine draft
s-mind-sets-itself-on-a-singular = Разум { CASE($a1, "gen") } устремляется к единственной жестокой цели, когда { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } ослепляет вспышка { CASE($a2, "gen") }: убить глав.
# machine draft
lifts-an-odd-device-to-s-eyes = { CAPITALIZE(CASE($a1, "nom")) } подносит странное устройство к глазам { CASE($a2, "gen") } и ослепляет { CASE($a2, "acc") } вспышкой, запечатлевая убийственные инструкции.
# machine draft
is-converted-into-a-blood-brother-by = { CAPITALIZE(CASE($a1, "nom")) } становится кровным братом по воле { CASE($a2, "gen") }
# machine draft
acts-just-a-bit-too-friendly-with = { CAPITALIZE(CASE($a1, "nom")) } ведёт себя слишком дружелюбно с { CASE($a2, "ins") }, почти превращая { CASE($a2, "acc") } в кровного брата.
# machine draft
is-brought-into-s-life-of-crime = { CAPITALIZE(CASE($a1, "nom")) } втягивается в преступную жизнь и шпионаж { CASE($a2, "gen") }.
# machine draft
suffering-the-wrath-of = { CAPITALIZE(CASE($a1, "nom")) } страдает от гнева { CASE($a2, "gen") }.
# machine draft
burns-and-turns-into-a-fine-red = { CAPITALIZE(CASE($a1, "nom")) } обжигает { CASE($a2, "acc") }, и { CAPITALIZE(CASE($a3, "nom")) } превращает { CASE($a4, "acc") } в тонкую красную взвесь.
# machine draft
explodes-into-a-million-pieces-for-defil = { CAPITALIZE(CASE($a1, "nom")) } взрывает { CASE($a2, "acc") } на миллион кусков за осквернение { CASE($a3, "gen") }.
# machine draft
angers-by-defiling-and-gets-obliterated = { CAPITALIZE(CASE($a1, "nom")) } гневит { CASE($a2, "acc") }, оскверняя { CASE($a3, "acc") }, и уничтожается.
# machine draft
as-they-get-annihilated-by = { CAPITALIZE(CASE($a1, "nom")) } { $a2 }, аннигилируясь под действием { CASE($a3, "gen") }.
# machine draft
cackles-hysterically = истерично хихикает
# machine draft
laughs-maniacally = безумно смеётся
# machine draft
grins-widely = широко ухмыляется
# machine draft
appears-concerned = выглядит обеспокоенным
# machine draft
reconsiders-their-life-decisions = пересматривает свои жизненные решения
# machine draft
has-a-blank-expression = с пустым выражением лица
# machine draft
appears-dejected = выглядит подавленным
# machine draft
is-filled-with-regret = полон сожаления
# machine draft
winces-in-despair = морщится в отчаянии
# machine draft
seizing-up-and-falling-limp-their-eyes = { $a1 } бессильно оседает, глаза мертвы и безжизненны
# machine draft
raising-the-flag-of-the-revolution-over = { $a1 } поднимает флаг революции над телами бывших диктаторов
# machine draft
the-banner-of-nanotrasen-flying-on-the = знамя Nanotrasen развевается на мостике { $a1 }, а рядом гордо стоит { $a2 }
# machine draft
the-dusting-of-after-they-got-too = Распыление { $a1 }, подошедшего слишком близко к объекту: { $a2 }
# machine draft
sweating-nervously-and-shielding-their-f = { $a1 } нервно потеет и прикрывает лицо, пока { $a2 } громко шумит
# machine draft
sweating-nervously-and-shielding-their-f-2 = { $a1 } нервно потеет и прикрывает лицо, пока { $a2 } пронзительно пищит
# machine draft
becomes-more-as-their-dna-has-folded = { CAPITALIZE($a1) } становится всё более { $a2 }, по мере того как в ДНК вплетается { $a3 }.
