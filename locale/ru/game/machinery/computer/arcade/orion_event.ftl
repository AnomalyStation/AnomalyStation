# machine draft
malfunctions-randomizing-in-game-stats = { CAPITALIZE(CASE($a1, "nom")) } неисправен, внутриигровые характеристики случайно меняются!
# machine draft
lets-out-a-somehow-reassuring-chime = { CAPITALIZE(CASE($a1, "nom")) } издаёт почему-то успокаивающий звон.
# machine draft
lets-out-a-somehow-ominous-chime = { CAPITALIZE(CASE($a1, "nom")) } издаёт какой-то зловещий звон.
# machine draft
something-slams-into-the-floor-around-ex = Что-то врезается в пол вокруг { CASE($a1, "gen") }, открывая его космосу!
# machine draft
a-new-floor-suddenly-appears-around-what = Вокруг { CASE($a1, "gen") } внезапно появляется новый пол. Что за чёрт?
# machine draft
as-you-look-through-it-you-find = Осматривая его, вы находите припасы и живого человека! { CAPITALIZE(CASE($a1, "nom")) } спасён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } с брошенного корабля! Вы также нашли { $a2 } Еды и { $a3 } Топлива.
# machine draft
was-lost-deep-in-the-wreckage-and = { CAPITALIZE(CASE($a1, "nom")) } потерян{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } глубоко среди обломков, а ваш корабль потерял { $a2 } Топлива, маневрируя к брошенному судну.
# machine draft
you-found-food-and-some-parts-amongst = Среди обломков вы нашли { $a1 } еды и немного деталей.
# machine draft
as-you-look-through-the-wreck-you = Осматривая обломки, вы не находите ничего особенно полезного.
# machine draft
raiders-have-come-aboard-your-ship = Рейдеры проникли на борт вашего корабля!{" "}
# machine draft
they-have-stolen-food-and-fuel = Они украли { $a1 } ед. еды и { $a2 } ед. топлива.
# machine draft
tried-to-fight-back-but-was-killed = { CAPITALIZE(CASE($a1, "nom")) } { GENDER($a1) ->
       *[male] пытался
        [female] пыталась
        [neuter] пыталось
        [plural] пытались
    } дать отпор, но { GENDER($a1) ->
       *[male] был убит
        [female] была убита
        [neuter] было убито
        [plural] были убиты
    }.
# machine draft
fortunately-you-fended-them-off-without = К счастью, вы отбились от них без проблем.
# machine draft
you-hear-battle-shouts-the-tramping-of = Вы слышите боевые кличи. Топот сапог по холодному металлу. Крики агонии. Шум выходящего воздуха. Вы сходите с ума?
# machine draft
something-strikes-you-from-behind-it-hur = Что-то бьёт вас сзади! Адски больно, похоже на тупое оружие, но там никого нет...
# machine draft
a-deadly-illness-has-been-contracted-was = Подхвачена смертельная болезнь! { CAPITALIZE(CASE($a1, "nom")) } убит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } болезнью.
# machine draft
you-suddenly-feel-slightly-nauseated = Вас внезапно слегка начинает тошнить.
# machine draft
you-suddenly-feel-extremely-nauseated-an = Вас внезапно сильно тошнит, и вы сгибаетесь, пока это не пройдёт.
# machine draft
an-overpowering-wave-of-nausea-consumes = Вас накрывает всепоглощающая волна тошноты. Вы сгибаетесь, и содержимое желудка готовится к эффектному выходу.
# machine draft
a-violent-gale-blows-past-you-and = Мимо вас проносится яростный шквал, и вы едва удерживаетесь на ногах!
# machine draft
a-sudden-gust-of-powerful-wind-slams = Внезапный порыв мощного ветра вдавливает { CASE($a1, "acc") } в пол!
# machine draft
but-your-crews-chance-of-reaching-orion = {" "}Но шансы вашего экипажа добраться до Ориона так малы, что генокрады, вероятно, обошли ваш корабль стороной...
# machine draft
you-have-reasonable-suspicion-there-may = {" "}У вас есть обоснованные подозрения, что может быть генокрад. Некоторые пункты меню изменены.
# machine draft
haha-fooled-you-there-are-no-changelings = Ха-ха, обманул вас, на борту нет генокрадов! (Сообщите об этом программисту :S )
# machine draft
and-s-arms-twist-and-contort-into = {" "}Руки { CASE($a1, "gen") } и { CASE($a2, "gen") } скручиваются и превращаются в гротескные клинки!
# machine draft
s-arm-twists-and-contorts-into-a = {" "}Рука { CASE($a1, "gen") } скручивается и превращается в гротескное лезвие!
# machine draft
the-changeling-vanish-into-space-through = {" "}{ $a1 }, { $a2 ->
        [s] генокрады исчезают
       *[other] генокрад исчезает
    } в космосе через шлюзы! Вы в безопасности... пока что.
# machine draft
sensing-unfavorable-odds = Чувствуются неблагоприятные шансы
# machine draft
after-a-failed-attack = После неудачной атаки
# machine draft
suddenly-breaking-nerve = Внезапно рвущийся нерв
# machine draft
corners-and-impales-them-through-the-sto = { CAPITALIZE(CASE($a1, "nom")) } загоняет { CASE($a2, "acc") } в угол и пронзает { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } насквозь через живот!
# machine draft
decapitates-in-a-single-cleaving-arc = { CAPITALIZE(CASE($a1, "nom")) } обезглавливает { CASE($a2, "acc") } одним рубящим взмахом!
# machine draft
you-valiantly-fight-off-the-changeling = {" "}Вы доблестно отбиваетесь от { $a1 ->
        [s] генокрадов
       *[other] генокрада
    }!
# machine draft
well-its-perfectly-good-food-you-cut = {" "}Что ж, вполне годная еда... Вы разделываете { $a1 ->
        [s] генокрадов
       *[other] генокрада
    } на мясо, получая { $a2 } Еды!
# machine draft
you-were-swept-away-into-the-black = Вас затягивает в чёрную дыру.
# machine draft
winks-out-just-as-suddenly-as-it = { CAPITALIZE(CASE($a1, "nom")) } исчезает так же внезапно, как и появился.
# machine draft
the-workers-at-the-port-are-shocked = Работники порта потрясены состоянием ваших первопроходцев. Видя такие скудные запасы, они жалеют вас и ваш экипаж и щедро дают вам немного припасов бесплатно!{" "}
# machine draft
fuel-food = (+{ $a1 } топлива, +{ $a2 } еды)
# machine draft
you-successfully-raided-the-spaceport-yo = Вы успешно ограбили космопорт! Вы получили { $a1 } Топлива и { $a2 } Еды! (+{ $a3 } топлива, +{ $a4 } еды)
# machine draft
you-failed-to-raid-the-spaceport-you = Вам не удалось ограбить космопорт! Вы потеряли { $a1 } Топлива и { $a2 } Еды, спасаясь бегством! ({ $a3 } топлива, { $a4 } еды)
# machine draft
you-were-gunned-down-by-space-port = Вас расстреляла охрана космопорта.
# machine draft
you-failed-to-raid-the-spaceport-you-2 = Вам не удалось ограбить космопорт! Вы потеряли { $a1 } Топлива и { $a2 } Еды, И { $a3 }, спасаясь бегством! ({ $a4 } топлива, { $a5 } еды, -Экипаж)
# machine draft
weewoo-weewoo-spaceport-security-en-rout = ВИУ-ВИУ! ВИУ-ВИУ! Охрана космопорта уже в пути!
# machine draft
something-slams-into-the-floor-around-lu = Что-то врезается в пол вокруг { CASE($a1, "gen") } — к счастью, не пробив его насквозь!
# machine draft
strange-reports-warn-of-changelings-infi = Тревожные сообщения предупреждают о генокрадах, проникающих в экипажи по пути на Орион...
# machine draft
the-changeling-bring-down-and-disembowel = { $a1 ->
    [s] Генокрады валят
   *[other] Генокрад валит
    } { CASE($a3, "acc") } и { $a1 ->
    [s] потрошат
   *[other] потрошит
    }, разбрызгивая кровь!
# machine draft
a-miniature-black-hole-suddenly-appears = Перед { CASE($a1, "ins") } внезапно появляется миниатюрная чёрная дыра и заживо пожирает { CASE($a2, "acc") }!
# machine draft
a-worker-at-the-port-is-inspired = {" "}Рабочий порта вдохновлён вашей решимостью и присоединяется к экипажу!
