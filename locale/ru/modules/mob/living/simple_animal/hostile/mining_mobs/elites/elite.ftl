# machine draft
reaches-for-with-arm-but-nothing-happens = { CAPITALIZE(CASE($a1, "nom")) } тянется к { CASE($a2, "dat") } рукой, но ничего не происходит.
# machine draft
you-reach-for-with-your-arm-but = Вы тянетесь рукой к { CASE($a1, "dat") }... но ничего не происходит.
# machine draft
convulses-as-s-arm-enters-its-radius = { CAPITALIZE(CASE($a1, "nom")) } содрогается, когда рука { CASE($a2, "gen") } попадает в радиус действия. О-о...
# machine draft
someone-has-activated-your-tumor-you-wil = <b>Кто-то активировал вашу опухоль.  Вы скоро вернётесь в бой, приготовьтесь!</b>
# machine draft
begins-to-convulse-your-instincts-tell-y = { CAPITALIZE(CASE($a1, "nom")) } начинает биться в конвульсиях. Ваши инстинкты велят отступить.
# machine draft
something-within-stirs = Что-то внутри { CASE($a1, "gen") } шевелится...
# machine draft
the-stirring-sounds-increase-in-volume = Звуки помешивания становятся громче!
# machine draft
you-have-been-chosen-to-play-as = <b>Вы выбраны для игры за Элиту Лаваленда.{"\u000A"}Через несколько секунд вы будете призваны на Лаваленд монстром, чтобы сразиться с вашим активатором насмерть.{"\u000A"}Ваши атаки переключаются кнопками в левом верхнем углу HUD и используются щелчком по целям или тайлам, как оружие.{"\u000A"}Хотя у противника может быть преимущество в виде мощного шахтёрского снаряжения и инструментов, у вас большая сила, обычно ограниченная ИИ-мобами.{"\u000A"}Чтобы победить, вам придётся использовать свои силы творчески для гарантированного убийства. Рекомендуется как можно скорее попробовать использовать все.{"\u000A"}Если вы победите, вы получите дополнительную информацию о дальнейших действиях. Удачи!</b>
# machine draft
the-stirring-stops-and-nothing-emerges-p = Помешивание прекращается, и ничего не появляется.  Возможно, попробуйте позже.
# BandaStation: code/modules/bitrunning/netpod/container.dm
emerges-from = { CAPITALIZE($a1) } покидает { CASE($a2, "acc") }!
# machine draft
has-been-awakened-in = { CAPITALIZE(CASE($a1, "nom")) } пробуждается в { CASE($a2, "pre") }!
# machine draft
has-been-challenged-in = В { CASE($a2, "pre") } брошен вызов: { $a1 }!
# machine draft
as-drops-the-core-into-appears-to = Когда { CAPITALIZE(CASE($a1, "nom")) } бросает ядро в { CASE($a2, "acc") }, { CAPITALIZE(CASE($a3, "nom")) } как будто раздувается.
# machine draft
this-one-seems-to-glow-with-a = { CAPITALIZE($a1) }  Этот, похоже, светится с большой интенсивностью.
# machine draft
suddenly-reappears-above = { CAPITALIZE(CASE($a1, "nom")) } внезапно появляется над { CASE($a2, "ins") }!
# machine draft
begins-to-convulse-violently-before-begi = { CAPITALIZE(CASE($a1, "nom")) } начинает яростно биться в конвульсиях, а затем рассеиваться.
# machine draft
as-closes-something-is-forced-up-from = Когда { CAPITALIZE(CASE($a1, "nom")) } закрывается, что-то выталкивается снизу.
# machine draft
as-the-life-in-the-activators-eyes = Когда жизнь в глазах активатора угасает, силовое поле вокруг вас гаснет, и вы чувствуете, как ваша сила стихает.{"\u000A"}Хотя этот ад - ваш дом, вам кажется, что вам здесь больше не рады.{"\u000A"}Без какого-либо руководства ваше предназначение теперь предстоит решать вам.
# machine draft
your-max-health-has-been-halved-but = <b>Ваше максимальное здоровье уменьшено вдвое, но теперь вы можете лечиться, стоя на своей опухоли. Это ваш единственный способ лечения.{"\u000A"}Помните: если кто-то взаимодействует с вашей опухолью, вас снова призовут сюда для нового боя. В таком случае вы восстановите полное максимальное здоровье.{"\u000A"}Также остерегайтесь собратьев-обитателей, они, вероятно, не обрадуются вам!</b>
# machine draft
note-that-you-are-a-lavaland-monster = Помните, что вы монстр Лаваленда и потому не союзник станции. Не сотрудничайте и не ведите себя дружелюбно с экипажем станции, кроме экстренных обстоятельств!
# machine draft
stabs-with-reviving-it = { CAPITALIZE(CASE($a1, "nom")) } колет { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }, оживляя его.
# machine draft
you-have-been-revived-by-while-you = Вас оживил{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    } { $a1 }. Хотя вы не можете говорить с { GENDER($a1) ->
       *[male] ним
        [female] ней
        [neuter] ним
        [plural] ними
    }, вы в большом долгу перед { CASE($a2, "ins") }.  Помогите { CASE($a3, "dat") } достичь { GENDER($a4) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } целей, невзирая на риск.
# machine draft
note-that-you-now-share-the-loyalties = Учтите, теперь вы разделяете лояльность { CASE($a1, "gen") }.  От вас ожидается, что вы не будете намеренно саботировать их фракцию, если не получите приказа!
# machine draft
convulses-as-your-arm-enters-its-radius = { CAPITALIZE(CASE($a1, "nom")) } бьётся в конвульсиях, когда ваша рука оказывается рядом. Инстинкты велят вам отступить.
# machine draft
it-appears-is-unable-to-be-revived = Похоже, { CASE($a1, "acc") } сейчас не получится воскресить. Возможно, стоит попробовать позже.
# machine draft
however-this-one-appears-to-be-less = { CAPITALIZE($a1) } Однако этот экземпляр выглядит не таким диким и спокойнее ведёт себя с людьми.
# machine draft
re-enter-the-tumor = Вернуться в опухоль?
# machine draft
despawn-yourself = Убрать себя из игры?
# machine draft
lavaland-elite = элита лаваленда
# machine draft
lavaland-elite-awakened = Элита лаваленда пробудилась
# machine draft
lavaland-elite-challenged = Элита лаваленда получила вызов
