# machine draft
text = { $a1 ->
        [wrapping] Перевязываем { CASE($a2, "acc") }
        [taping] Заклеиваем { CASE($a2, "acc") }
        [suturing] Зашиваем { CASE($a2, "acc") }
       *[applying] Накладываем на { CASE($a2, "acc") }
    }...
# BandaStation: code/game/objects/items/stacks/medical.dm
starts-to-apply-on-self = { CAPITALIZE($a1) } начинает применять { CASE($a2, "acc") } на себя...
# BandaStation: code/game/objects/items/stacks/medical.dm
you-begin-applying-on-yourself = Вы начинаете применять { CASE($a1, "acc") } на себя...
# BandaStation: code/game/objects/items/stacks/medical.dm
starts-to-apply-on = { CAPITALIZE($a1) } начинает применять { CASE($a2, "acc") } на { CASE($a3, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-begin-applying-on = Вы начинаете применять { CASE($a1, "acc") } на { CASE($a2, "pre") }...
# BandaStation: code/game/objects/items/stacks/medical.dm
applies-on = { CAPITALIZE($a1) } применяет { CASE($a2, "acc") } на { CASE($a3, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-apply-on = Вы применяете { CASE($a1, "acc") } на { CASE($a2, "pre") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
all-used-up = всё истрачено!
# machine draft
treated = обработано: { CASE($a1, "nom") }
# BandaStation: code/game/objects/items/stacks/medical.dm
fully-treated = полностью обработано
# BandaStation: code/game/objects/items/stacks/medical.dm
assessing-injury = оценка травмы...
# machine draft
dead = { GENDER($a1) ->
        [female] мертва
        [neuter] мертво
        [plural] мертвы
       *[male] мёртв
    }!
# machine draft
no = нет { CASE($a1, "gen") }!
# machine draft
is-not-organic = { CAPITALIZE(CASE($a1, "nom")) } не органическ{ GENDER($a1) ->
        [female] ая
        [neuter] ое
        [plural] ие
       *[male] ий
    }!
# machine draft
is-not-bleeding-or-bruised = { CAPITALIZE(CASE($a1, "nom")) }: нет ни кровотечения, ни ушибов!
# machine draft
is-fully-treated-give-it-time = { CAPITALIZE(CASE($a1, "nom")) }: всё обработано, дайте время!
# machine draft
is-not-hurt = { CAPITALIZE(CASE($a1, "nom")) }: повреждений нет!
# machine draft
cant-heal-with = нельзя лечить { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }!
# machine draft
cant-heal-with-2 = нельзя лечить с помощью { CASE($a1, "gen") }!
# BandaStation: code/game/objects/items/stacks/medical.dm
no-organic-tissue = нет органических тканей!
# BandaStation: code/game/objects/items/stacks/medical.dm
not-hurt = нет повреждений!
# machine draft
applies-on-s = { CAPITALIZE(CASE($a1, "nom")) } применяет { CASE($a2, "acc") } на { CASE($a4, "acc") } у { CASE($a3, "gen") }.
# machine draft
you-apply-on-s = Вы применяете { CASE($a1, "acc") } на { CASE($a3, "acc") } у { CASE($a2, "gen") }.
# machine draft
cant-gauze = нельзя наложить марлю!
# machine draft
no-wounds = нет ран!
# machine draft
already-bandaged = уже перевязано!
# machine draft
bandage-is-clean = повязка чистая!
# machine draft
begins-expertly-wrapping-the-wounds-on-s = { CAPITALIZE(CASE($a1, "nom")) } умело начинает перевязывать раны { $a2 ->
        [his] у себя на { CASE($a3, "pre") }
        [her] у себя на { CASE($a3, "pre") }
        [its] у себя на { CASE($a3, "pre") }
        [their] у себя на { CASE($a3, "pre") }
       *[other] на { CASE($a3, "pre") } у { CASE($a2, "gen") }
    } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-quickly-wrapping-the-wounds-on = Вы начинаете быстро перевязывать раны на { CASE($a1, "pre") } с помощью { CASE($a2, "gen") }, следуя голографическим подсказкам...
# machine draft
you-begin-quickly-wrapping-the-wounds-on-2 = Вы начинаете быстро перевязывать раны на { CASE($a2, "pre") } { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }, следуя голографическим подсказкам...
# machine draft
begins-wrapping-the-wounds-on-with = { CAPITALIZE(CASE($a1, "nom")) } начинает перевязывать себе раны на { CASE($a3, "pre") } с помощью { CASE($a4, "gen") }...
# machine draft
you-begin-wrapping-the-wounds-on-your = Вы начинаете перевязывать себе раны на { CASE($a1, "pre") } с помощью { CASE($a2, "gen") }...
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
wrapped = перевязано: { CASE($a1, "nom") }
# machine draft
applies-to-s = { CAPITALIZE(CASE($a1, "nom")) } накладывает { CASE($a2, "acc") } { $a3 ->
        [his] себе на { CASE($a4, "acc") }
        [her] себе на { CASE($a4, "acc") }
        [its] себе на { CASE($a4, "acc") }
        [their] себе на { CASE($a4, "acc") }
       *[other] на { CASE($a4, "acc") } у { CASE($a3, "gen") }
    }.
# machine draft
you-bandage-the-wounds-on-your = Вы бинтуете себе раны на { CASE($a1, "pre") }.
# machine draft
you-bandage-the-wounds-on-s = Вы бинтуете раны на { CASE($a2, "pre") } { CASE($a1, "gen") }.
# machine draft
you-wrap-your-with = Вы обматываете { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }.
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
cuts-into-pieces-of-cloth-with = { CAPITALIZE($a1) } разрезает { CASE($a2, "acc") } в куски ткани с помощью { CASE($a3, "gen") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-cut-into-pieces-of-cloth-with = Вы разрезаете { CASE($a1, "acc") } в куски ткани с помощью { CASE($a2, "gen") }.
# BandaStation: code/game/objects/items/stacks/medical.dm
you-hear-cutting = Вы слышите, как кто-то режет.
# BandaStation: code/game/objects/items/stacks/medical.dm
cuts-into-pieces-of-cloth = { CAPITALIZE(CASE($a1, "nom")) } разрезает { CASE($a2, "acc") } в куски ткани.
# machine draft
begins-tightening-around-neck-it-looks-l = { CAPITALIZE(CASE($a1, "nom")) } начинает затягивать { CASE($a2, "acc") } у себя на шее! Похоже, { GENDER($a1) ->
        [female] она забыла
        [neuter] оно забыло
        [plural] они забыли
       *[male] он забыл
    }, как пользоваться медикаментами!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-bludgeoning-self-with-it-looks-like = { CAPITALIZE($a1) } дубасит себя { CASE($a3, "ins") }! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить самоубийство!
# machine draft
is-squeezing-into-mouth-nt-know-that = { CAPITALIZE(CASE($a1, "nom")) } выдавливает { CASE($a2, "acc") } себе в рот! Неужели { WORD($a5) } не зна{ GENDER($a1) ->
        [plural] ют
       *[other] ет
    }, что эта штука токсична?
# BandaStation: code/game/objects/items/stacks/medical.dm
open-it-first = сначала откройте!
# BandaStation: code/game/machinery/_machinery.dm
opened = открыта
# BandaStation: code/game/objects/items/stacks/medical.dm
no-fractures = нет переломов!
# BandaStation: code/game/objects/items/stacks/medical.dm
is-squirting-all-of-into-mouth-thats = { CAPITALIZE($a1) } выдавливает { CASE($a2, "acc") } в свой рот! Это неправильная процедура! Кажется, { GENDER($a1) ->
       *[male] он
        [female] она
        [neuter] оно
        [plural] они
    } пытается совершить суицид!
# BandaStation: code/game/objects/items/stacks/medical.dm
screws-up-like-an-idiot-and-still = { CAPITALIZE($a1) } облажался, как идиот, и всё равно умер!
# machine draft
heal = Лечить
# machine draft
auto-heal = Автолечение
# machine draft
manual-heal = Ручное лечение
# machine draft
shred-into-cloth = Порвать на ткань
