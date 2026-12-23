# BandaStation: code/modules/mob/living/carbon/human/_species.dm
the-footwear-around-here-isnt-compatible = Обувь здесь не подходит к вашим ступам!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-need-a-jumpsuit-before-you-can = Вам нужно сперва надеть комбинезон, чтобы прикрепить { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-need-a-suit-before-you-can = Вам нужно сперва надеть костюм, чтобы прикрепить { CASE($a1, "acc") }!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
is-too-big-to-attach = { CAPITALIZE(CASE($a1, "nom")) } имеет слишком большой размер!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
start-putting-on = { CAPITALIZE(CASE($a1, "nom")) } начинает надевать { CASE($a2, "acc") }...
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-start-putting-on = Вы начинаете надевать { CASE($a1, "acc") }...
# machine draft
you-feel-weak = Вы чувствуете слабость.
# machine draft
you-mutate = Вы мутируете!
# machine draft
your-hair-starts-to-fall-out-in = Ваши волосы начинают выпадать клочьями...
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-dont-want-to-harm = Вы не хотите причинить вред { CASE($a1, "dat") }!
# machine draft
cant-attack = нельзя атаковать!
# machine draft
s-misses = { CAPITALIZE(CASE($a1, "nom")) } промахивается по { CASE($a3, "dat") }!
# machine draft
you-avoid-s = Вы уклоняетесь от удара { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-swoosh = Вы слышите свист!
# machine draft
your-misses = Вы промахиваетесь по { CASE($a2, "dat") }!
# machine draft
you = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } вас!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you-2 = Вы { WORD($a1) } { CASE($a2, "acc") }!
# machine draft
s-briefly-winds = { CAPITALIZE(CASE($a1, "nom")) } ударом ненадолго выбивает дух из { CASE($a3, "gen") }!
# machine draft
you-are-briefly-winded-by-s = { CAPITALIZE(CASE($a1, "nom")) } ударом ненадолго выбивает из вас дух!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-hear-a-thud = Вы слышите стук!
# machine draft
your-briefly-winds = Вы ненадолго выбиваете дух из { CASE($a2, "gen") }!
# machine draft
s-hits-so-hard-their-eyes-water = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } так сильно, что у { GENDER($a3) ->
        [female] неё
        [plural] них
       *[other] него
    } слезятся глаза! Ауч!
# machine draft
you-are-hit-viciously-by-s-and = { CAPITALIZE(CASE($a1, "nom")) } так яростно бьёт вас, что у вас слезятся глаза!
# machine draft
your-causes-to-tear-up = Вы бьёте { CASE($a2, "acc") } так, что у { GENDER($a2) ->
        [female] неё
        [plural] них
       *[other] него
    } наворачиваются слёзы!
# machine draft
s-hits-so-hard-they-are-sent = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } так сильно, что { GENDER($a3) ->
        [female] она
        [neuter] оно
        [plural] они
       *[other] он
    } шата{ GENDER($a3) ->
        [plural] ются
       *[other] ется
    } от боли! Чёрт!
# machine draft
you-are-hit-viciously-by-s-and-2 = { CAPITALIZE(CASE($a1, "nom")) } яростно бьёт вас, и всё вокруг расплывается!
# machine draft
your-causes-to-go-stumbling-about-in = От вашего удара { CASE($a2, "nom") } бред{ GENDER($a2) ->
        [plural] ут
       *[other] ёт
    }, спотыкаясь, в полном замешательстве!
# machine draft
s-hits-so-hard-they-are-sent-2 = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } так сильно, что { GENDER($a3) ->
        [female] она
        [neuter] оно
        [plural] они
       *[other] он
    } шата{ GENDER($a3) ->
        [plural] ются
       *[other] ется
    }, ничего не видя от боли! Проклятье!
# machine draft
you-are-hit-viciously-by-s-and-3 = { CAPITALIZE(CASE($a1, "nom")) } яростно бьёт вас, и всё вокруг расплывается в слепящей мути!
# machine draft
your-causes-to-go-stumbling-about-in-2 = От вашего удара { CASE($a2, "nom") } бред{ GENDER($a2) ->
        [plural] ут
       *[other] ёт
    }, спотыкаясь вслепую, в полном замешательстве!
# machine draft
s-hits-so-hard-you-knock-them = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } так сильно, что сбивает { GENDER($a3) ->
        [female] её
        [plural] их
       *[other] его
    } с ног! Охренеть!
# machine draft
you-are-hit-viciously-by-s-and-4 = { CAPITALIZE(CASE($a1, "nom")) } яростно бьёт вас, и вы летите кувырком!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-hear-a-sickening-thud = Вы слышите противный стук!
# machine draft
your-lands-and-you-send-sailing-off = Ваш удар достигает цели, и { CASE($a2, "nom") } лет{ GENDER($a2) ->
        [plural] ят
       *[other] ит
    } с ног!
# machine draft
s-hits-so-hard-you-hit-them = { CAPITALIZE(CASE($a1, "nom")) } бьёт { CASE($a3, "acc") } так сильно, что с громким хрустом сбивает { GENDER($a3) ->
        [female] её
        [plural] их
       *[other] его
    } с ног! Чёрт побери!
# machine draft
you-are-hit-viciously-by-s-and-5 = { CAPITALIZE(CASE($a1, "nom")) } яростно бьёт вас, и, летя кувырком, вы чувствуете невыносимую боль!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-hear-a-sickening-crack-and-a = Вы слышите противный хруст и последующий стук!
# machine draft
your-lands-and-is-sent-crashing-to = Ваш удар достигает цели, и { CASE($a2, "nom") } с чудовищной силой рух{ GENDER($a2) ->
        [plural] ают
       *[other] ает
    } на пол! Боже мой!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
attempts-to-touch = { CAPITALIZE(CASE($a1, "nom")) } пытается прикоснуться к { CASE($a2, "dat") }!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
attempts-to-touch-you = { CAPITALIZE(CASE($a1, "nom")) } пытается прикоснуться к вам!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
you-attempt-to-touch = Вы пытаетесь прикоснуться к { CASE($a1, "dat") }!
# machine draft
an-unremarkable-species = Ничем не примечательный вид.
# machine draft
no-species-description-set-file-a-bug = Описание вида не задано, сообщите об ошибке!
# machine draft
no-species-lore-set-file-a-bug = Лор вида не задан, отправьте баг-репорт!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
brutal-weakness = Слабость к ушибам
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-weak-to-brute-damage = { CAPITALIZE($a1) } слабы к получению ушибов.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
brutal-resilience = Устойчивость к ушибам
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-resilient-to-brute-damage = { CAPITALIZE($a1) } устойчивы к получению ушибов.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
burn-weakness = Слабость к ожогам
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-weak-to-burn-damage = { CAPITALIZE($a1) } слабы к получению ожогов.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
burn-resilience = Устойчивость к ожогам
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-resilient-to-burn-damage = { CAPITALIZE($a1) } устойчивы к получению ожогов.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
shock-vulnerability = Уязвимость к шоку
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-vulnerable-to-being-shocked = { CAPITALIZE($a1) } уязвимы к ударам от тока.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
shock-resilience = Устойчивость к току
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-resilient-to-being-shocked = { CAPITALIZE($a1) } устойчивы к ударам от тока.
# machine draft
tough-frame = Прочный каркас
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
heat-vulnerability = Уязвимость к жаре
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-vulnerable-to-high-temperatures = { CAPITALIZE($a1) } уязвимы к высоким температурам.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
heat-resilience = Устойчивость к жаре
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-resilient-to-hotter-environments = { CAPITALIZE($a1) } устойчивы к высоким температурам.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
cold-vulnerability = Уязвимость к холоду
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-vulnerable-to-cold-temperatures = { CAPITALIZE($a1) } узвимы к низким температурам.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
cold-resilience = Устойчивость к холоду
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
are-resilient-to-colder-environments = { CAPITALIZE($a1) } устойчивы к низким температурам.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
bloodletted = Обескровленный
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
do-not-have-blood = { CAPITALIZE($a1) } не имеют крови.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
blood-is-which-can-make-receiving-medica = Кровь у { $a1 } - { $a2 }, что может затруднить получение медицинской помощи.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
exotic-blood = Экзотическая кровь
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
have-type-blood-which-can-make-receiving = Кровь у { $a1 } - тип "{ $a2 }", что может затруднить получение медицинской помощи.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
limbs-easily-reattached = Конечности легко прикрепляются
# machine draft
limbs-are-easily-readded-and-as-such = Конечности { CASE($a1, "gen") } легко возвращаются на место и не требуют операции. Просто подберите и вставьте обратно, чемпион!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
limbs-easily-dismembered = Конечности легко расчленяются
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
limbs-are-not-secured-well-and-as = Конечности у { $a1 } не закреплены хорошо, и потому их легко расчленить.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
easily-wounded = Легко ранимый
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
skin-is-very-weak-and-fragile-they = Кожа у { $a1 } очень слабая и хрупкая. Им гораздо легче получить серьезные раны.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
toxins-lover = Любитель токсинов
# machine draft
toxins-damage-dealt-to-are-reversed-heal = Урон токсинами, наносимый { CASE($a1, "dat") }, инвертирован - лечение токсинов будет вредить, а нанесение токсинов - лечить. Осторожнее с очищающими химикатами!
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
no-genes = Нет генов
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
have-no-genes-making-genetic-scrambling = У { $a1 } нет генов, что делает генетический скрэмблинг бесполезным оружием, но также лишает их возможности получить генетические способности.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
no-respiration = Бездыханные
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
have-no-need-to-breathe = { CAPITALIZE($a1) } не нужно дышать!
# machine draft
undead = Нежить
# machine draft
are-of-the-undead-the-undead-do = { CAPITALIZE(CASE($a1, "nom")) } - нежить! Нежить не нуждается в еде и дыхании, и большинство вирусов не способны заразить ходячий труп. Их заботы в основном сводятся к тому, чтобы остаться целыми.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
more = менее
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
less = более
# machine draft
alcohol-weakness = Слабость к алкоголю
# machine draft
alcohol-tolerance = Устойчивость к алкоголю
# machine draft
livers-are-susceptable-to-alcohol-than-h = { $a1 }: печень { $a2 } устойчива к алкоголю, чем человеческая, примерно на { $a3 }%.
# machine draft
toxin-resistant-liver = Печень, устойчивая к токсинам
# machine draft
toxin-vulnerable-liver = Печень, уязвимая к токсинам
# machine draft
livers-are-capable-of-rapidly-shrugging = { $a1 }: печень способна быстро выводить { $a2 }u токсинов — это { $a3 ->
        [more] больше
       *[less] меньше
    }, чем у людей.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
breathing = Дышит { $a1 }
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
must-breathe-to-survive-you-receive-a = { CAPITALIZE($a1) } должны дышать { $a2 }, чтобы выжить. Вы получаете баллон по прибытии.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
native-speaker = Родной язык
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
alongside-gain-the-ability-to-speak = Вместе с { $a1 }, { $a2 } так же могут говорить на { $a3 }.
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
foreign-speaker = Иностраннцы
# BandaStation: code/modules/mob/living/carbon/human/_species.dm
may-not-speak-but-they-can-speak = { CAPITALIZE($a1) } не могут говорить на { $a2 }, но зато знают { $a3 }.
# machine draft
are-more-resistant-to-slashing-and-stabb = { CAPITALIZE($a1) } лучше противостоят режущим и колющим ударам, но более уязвимы к дробящим.
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }!
