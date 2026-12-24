# BandaStation: code/datums/components/twohanded.dm
cant-wield = невозможно взять в хват!
# BandaStation: code/datums/components/twohanded.dm
cant-carry-in-one-hand = нельзя взять в одну руку!
# BandaStation: code/datums/components/twohanded.dm
not-enough-hands = не хватает рук!
# machine draft
you-start-picking-up = Вы начинаете поднимать { CASE($a1, "acc") }...
# machine draft
blocks-with = { CAPITALIZE(CASE($a1, "nom")) } блокирует { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }!
# machine draft
lights-with = { CAPITALIZE(CASE($a1, "nom")) } поджигает { CASE($a2, "acc") } с помощью { CASE($a3, "gen") }.
# BandaStation: code/modules/mob/living/inhand_holder.dm
you-set-down-gently-on-the-ground = Вы осторожно кладете { CASE($a1, "acc") } на землю.
# BandaStation: code/game/objects/items.dm
pick-new-color = Выберите новый цвет
# BandaStation: code/game/objects/items.dm
tries-to-put-on = { CAPITALIZE(CASE($a1, "nom")) } пытается экипировать { CASE($a2, "acc") } на { CASE($a3, "acc") }.
# BandaStation: code/game/objects/items.dm
tries-to-put-on-you = { CAPITALIZE(CASE($a1, "nom")) } пытается экипировать на вас { CASE($a2, "acc") }.
# BandaStation: code/game/objects/items.dm
tried-equipping-you-with = пытался экипировать на вас { CASE($a1, "acc") }
# BandaStation: code/game/objects/items.dm
you-feel-someone-trying-to-put-something = Вы чувствуете, как кто-то пытается что-то экипировать на вас.
# BandaStation: code/game/objects/items.dm
you-try-to-put-on = Вы пытаетесь экипировать { CASE($a1, "acc") } на { CASE($a2, "pre") }...
# machine draft
your-claws-arent-capable-of-such-fine = Ваши когти не способны на такую тонкую работу!
# machine draft
cant-pick-up = не поднять!
# machine draft
looks-like-just-bit-something-they-shoul = По виду { CASE($a1, "gen") } ясно: на зуб попало что-то не то!
# machine draft
oh-god-was-that-a-crunch-that = О БОЖЕ! Это что, хрустнуло? Ощущения совсем нехорошие!!
# machine draft
looks-like-just-bitten-into-something-ha = По виду { CASE($a1, "gen") } ясно: на зуб попало что-то твёрдое.
# machine draft
eugh-did-i-just-bite-into-something = Фу! Это что, мне сейчас что-то попалось на зуб?
# machine draft
something-strange-was-in = В { CASE($a1, "pre") } было что-то странное...
# machine draft
i-just-bit-something-strange = Мне на зуб попалось что-то странное...
# machine draft
you-swallow-hard = Вы с трудом сглатываете. { $a1 }
# machine draft
something-small-was-in = В { CASE($a1, "pre") } было что-то маленькое...
# machine draft
you-vomit-up-a = Вы выблёвываете { CASE($a1, "acc") }! { $a2 }
# machine draft
was-that-in = Это было в { CASE($a1, "pre") }?
# machine draft
morbid = жуткий
# machine draft
it-seems-quite-practical-for-particularl = Выглядит весьма практичным для особо жутких процедур и экспериментов.
# machine draft
bluespace-active = блюспейс-активный
# machine draft
it-is-highly-active-in-bluespace-and = Предмет очень активен в блюспейсе и будет вызывать сбои телепортов.
# machine draft
insulated = изолированный
# machine draft
it-is-made-from-a-robust-electrical = Сделано из прочного электроизолятора и не пропускает проходящий сквозь него ток!
# machine draft
partially-insulated = частично изолированный
# machine draft
it-is-made-from-a-poor-insulator = Сделано из плохого изолятора, который ослабляет (но не блокирует полностью) проходящие сквозь него удары током.
# machine draft
form-fitting = облегающий
# machine draft
it-does-not-block-modsuits-from-deployin = При ношении не мешает развёртыванию модсьютов.
# machine draft
item = предмет
# machine draft
looks-like-this-used-to-be-some = { WORD($a1) }{"\u000A"}Похоже, когда-то давно это было { CASE($a2, "ins") }.
# machine draft
text = { WORD($a1) }
# machine draft
looks-like-this-was-some-time-ago = Похоже, какое-то время назад это было вот чем: { CASE($a1, "nom") }.
# machine draft
broken = { GENDER($a1) ->
         [female] сломанная
         [neuter] сломанное
         [plural] сломанные
        *[other] сломанный
    } { CASE($a1, "nom") }
    .gen = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанного
         [plural] сломанных
        *[other] сломанного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанному
         [plural] сломанным
        *[other] сломанному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
         [female] сломанную
         [neuter] сломанное
         [plural] сломанные
        *[other] сломанный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанным
         [plural] сломанными
        *[other] сломанным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
         [female] сломанной
         [neuter] сломанном
         [plural] сломанных
        *[other] сломанном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
# machine draft
this-used-to-be-but-it-sure = Когда-то это было вот чем: { CASE($a1, "nom") }, но теперь уж точно нет.
# machine draft
force-very-low = <b>Сила:</b> очень низкая
# machine draft
force-low = <b>Сила:</b> низкая
# machine draft
force-medium = <b>Сила:</b> средняя
# machine draft
force-high = <b>Сила:</b> высокая
# machine draft
force-robust = <b>Сила:</b> мощная
# machine draft
force-very-robust = <b>Сила:</b> очень мощная
# machine draft
force-exceptionally-robust = <b>Сила:</b> исключительно мощная
# machine draft
force-holy = <b>Сила:</b> святая
# machine draft
force-painful = <b>Сила:</b> болезненная
# machine draft
force-infinite = <b>Сила:</b> БЕСКОНЕЧНАЯ
# machine draft
force-robust-against-germs = <b>Сила:</b> мощная... против микробов
# machine draft
force-lord-singuloth-himself = <b>Сила:</b> САМ ЛОРД СИНГУЛОТ
