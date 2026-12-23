# machine draft
text = { $a1 } { $a2 }...
# BandaStation: code/game/objects/items/stacks/medical.dm
starts-to-apply-on-self = { $a1 } начинает применять { CASE($a2, "acc") } на себя...
# BandaStation: code/game/objects/items/stacks/medical.dm
you-begin-applying-on-yourself = Вы начинаете применять { CASE($a1, "acc") } на себя...
# BandaStation: code/game/objects/items/stacks/medical.dm
starts-to-apply-on = { $a1 } начинает применять { CASE($a2, "acc") } на { CASE($a3, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-begin-applying-on = Вы начинаете применять { CASE($a1, "acc") } на { CASE($a2, "pre") }...
# BandaStation: code/game/objects/items/stacks/medical.dm
applies-on = { $a1 } применяет { CASE($a2, "acc") } на { CASE($a3, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-apply-on = Вы применяете { CASE($a1, "acc") } на { CASE($a2, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
all-used-up = всё истрачено!
# machine draft
treated = обработано { $a1 }
# BandaStation: code/game/objects/items/stacks/medical.dm
fully-treated = полностью обработано
# BandaStation: code/game/objects/items/stacks/medical.dm
assessing-injury = оценка травмы...
# BandaStation: code/game/objects/items/stacks/medical.dm
dead = мёртв!
# machine draft
no = нет { CASE($a1, "gen") }!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-not-organic = { $a1 } не органическая!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-not-bleeding-or-bruised = { $a1 } не кровоточит или не повреждена!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-fully-treated-give-it-time = { $a1 } полностью обработана - дайте время!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-not-hurt = { $a1 } не повреждена!
# machine draft
cant-heal-with = нельзя лечить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }!
# machine draft
cant-heal-with-2 = нельзя лечить с помощью { CASE($a1, "gen") }!
# BandaStation: code/game/objects/items/stacks/medical.dm
no-organic-tissue = нет органических тканей!
# BandaStation: code/game/objects/items/stacks/medical.dm
not-hurt = нет повреждений!
# BandaStation: code/game/objects/items/stacks/medical.dm
applies-on-s = { $a1 } применяет { CASE($a2, "acc") } на { $a4 } у { CASE($a3, "gen") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-apply-on-s = Вы применяете { CASE($a1, "acc") } на { $a3 } у { CASE($a2, "gen") }.
# machine draft
cant-gauze = нельзя наложить марлю!
# machine draft
no-wounds = нет ран!
# machine draft
already-bandaged = уже перевязано!
# machine draft
bandage-is-clean = повязка чистая!
# machine draft
begins-expertly-wrapping-the-wounds-on-s = { CAPITALIZE(CASE($a1, "nom")) } умело начинает перевязывать раны на { CASE($a3, "pre") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-quickly-wrapping-the-wounds-on = Вы начинаете быстро перевязывать раны на { CASE($a1, "pre") } с помощью { CASE($a2, "gen") }, следуя голографическим подсказкам...
# machine draft
you-begin-quickly-wrapping-the-wounds-on-2 = Вы начинаете быстро перевязывать раны на { CASE($a2, "pre") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }, следуя голографическим подсказкам...
# machine draft
begins-wrapping-the-wounds-on-with = { CAPITALIZE(CASE($a1, "nom")) } начинает перевязывать раны на { CASE($a3, "pre") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-wrapping-the-wounds-on-your = Вы начинаете перевязывать раны на вашем { CASE($a1, "pre") } с помощью { CASE($a2, "gen") }...
# machine draft
begins-wrapping-the-wounds-on-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает перевязывать раны на { CASE($a3, "pre") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-wrapping-the-wounds-on-s = Вы начинаете перевязывать раны на { CASE($a2, "pre") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }...
# machine draft
begins-to-wrap-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает обматывать { CASE($a3, "acc") } { CASE($a2, "gen") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-to-wrap-your-with = Вы начинаете обматывать { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }...
# machine draft
you-begin-to-wrap-s-with = Вы начинаете обматывать { CASE($a2, "acc") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }...
# machine draft
wrapped = завёрнуто { $a1 }
# machine draft
applies-to-s = { CAPITALIZE(CASE($a1, "nom")) } применяет { CASE($a2, "acc") } на { CASE($a3, "pre") } { CASE($a4, "pre") }.
# machine draft
you-bandage-the-wounds-on-your = Вы бинтуете раны на своём { CASE($a1, "pre") }.
# machine draft
you-bandage-the-wounds-on-s = Вы бинтуете раны на { CASE($a2, "pre") } { CASE($a1, "gen") }.
# machine draft
you-wrap-your-with = Вы обматываете свой { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
# machine draft
you-wrap-s-with = Вы обматываете { CASE($a2, "acc") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }.
# machine draft
used = использовано { $a1 }
# machine draft
dirty = грязный { $a1 }
# machine draft
worn = носимый { $a1 }
# BandaStation: code/game/objects/items/stacks/medical.dm
not-enough-gauze = не хватает марли!
# BandaStation: code/game/objects/items/stacks/medical.dm
cuts-into-pieces-of-cloth-with = { $a1 } разрезает { CASE($a2, "acc") } в куски ткани с помощью { CASE($a3, "gen") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-cut-into-pieces-of-cloth-with = Вы разрезаете { CASE($a1, "acc") } в куски ткани с помощью { CASE($a2, "gen") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-hear-cutting = Вы слышите, как кто-то режет.
# BandaStation: code/game/objects/items/stacks/medical.dm
cuts-into-pieces-of-cloth = { CAPITALIZE(CASE($a1, "nom")) } разрезает { CASE($a2, "acc") } в куски ткани.
# machine draft
begins-tightening-around-neck-it-looks-l = { CAPITALIZE(CASE($a1, "nom")) } начинает затягивать { CASE($a2, "acc") } вокруг { GENDER($a3) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } шеи! Похоже, { GENDER($a4) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } забыл{ GENDER($a4) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }, как пользоваться медикаментами!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-bludgeoning-self-with-it-looks-like = { $a1 } дубасит себя { CASE($a3, "ins") }! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# machine draft
is-squeezing-into-mouth-nt-know-that = { CAPITALIZE(CASE($a1, "nom")) } выдавливает { CASE($a2, "acc") } себе в рот { CASE($a3, "gen") }! Разве { CAPITALIZE(CASE($a4, "nom")) } не знает{ $a5 }, что это токсично?
# BandaStation: code/game/objects/items/stacks/medical.dm
open-it-first = сначала откройте!
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# BandaStation: code/game/objects/items/stacks/medical.dm
no-fractures = нет переломов!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-squirting-all-of-into-mouth-thats = { $a1 } выдавливает { CASE($a2, "acc") } в свой рот! Это неправильная процедура! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить суицид!
# BandaStation: code/game/objects/items/stacks/medical.dm
screws-up-like-an-idiot-and-still = { $a1 } облажался, как идиот, и всё равно умер!
