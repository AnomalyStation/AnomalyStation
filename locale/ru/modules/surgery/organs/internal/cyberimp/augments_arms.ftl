# machine draft
the-electromagnetic-pulse-causes-to-malf = Электромагнитный импульс вызывает сбой { CASE($a1, "gen") }!
# machine draft
retracts-back-into = { CAPITALIZE(CASE($a1, "nom")) } втягивает { CASE($a2, "acc") } обратно в { CASE($a4, "acc") }.
# machine draft
snaps-back-into-your = { CAPITALIZE(CASE($a1, "nom")) } втягивается обратно в вашу { CASE($a2, "acc") }.
# machine draft
you-hear-a-short-mechanical-noise = Вы слышите короткий механический звук.
# machine draft
your-interferes-with = Ваш { $a1 } мешает { CASE($a2, "dat") }!
# machine draft
you-drop-to-activate = Вы бросаете { CASE($a1, "acc") }, чтобы активировать { CASE($a2, "acc") }!
# machine draft
extends-from = { CAPITALIZE(CASE($a1, "nom")) } выдвигает { CASE($a2, "acc") } из { CASE($a4, "gen") }.
# machine draft
you-extend-from-your = Вы выдвигаете { CASE($a1, "acc") } из своей { CASE($a2, "gen") }.
# machine draft
the-implant-doesnt-respond-it-seems-to = Имплант не реагирует. Похоже, он сломан...
# machine draft
a-loud-bang-comes-from-s = Громкий хлопок раздаётся из { CASE($a2, "gen") } { CASE($a1, "gen") }!
# machine draft
you-feel-an-explosion-erupt-inside-your = Вы чувствуете, как внутри вашей { CASE($a1, "gen") } происходит взрыв, когда ваш имплант ломается!
# machine draft
experimental-stamp-unlocked = экспериментальная печать разблокирована
# machine draft
integrated-knife-unlocked = встроенный нож разблокирован
# machine draft
your-arm-spasms-wildly = ваша рука судорожно дёргается!
# machine draft
your-arm-stops-spasming = ваша рука перестаёт дёргаться!
# machine draft
you-try-to-but-lose-your-balance = Вы пытаетесь { $a1 ->
        [punch] ударить
        [smash] сокрушить
        [pummel] отмутузить
        [bash] треснуть
       *[slam] впечатать
    } { CASE($a2, "acc") }, но теряете равновесие и падаете!
# machine draft
your-muscles-spasm = Ваши мышцы сводит судорогой!
# machine draft
ed = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [punch] бьёт кулаком
        [smash] крушит
        [pummel] мутузит
        [bash] дубасит
       *[slam] впечатывает
    } { CASE($a3, "acc") }{ $a4 }!
# machine draft
into = {" "}в { CASE($a1, "acc") }
# machine draft
youre-ed-by = { CAPITALIZE(CASE($a2, "nom")) } { $a1 ->
        [punch] бьёт кулаком
        [smash] крушит
        [pummel] мутузит
        [bash] дубасит
       *[slam] впечатывает
    } вас{ $a3 }!
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you = Вы { $a1 ->
        [punch] бьёте кулаком
        [smash] крушите
        [pummel] мутузите
        [bash] дубасите
       *[slam] впечатываете
    } { CASE($a2, "acc") }{ $a3 }!
# machine draft
s = атака { CASE($a1, "gen") }
    .gen = атаки { CASE($a1, "gen") }
    .dat = атаке { CASE($a1, "gen") }
    .acc = атаку { CASE($a1, "gen") }
    .ins = атакой { CASE($a1, "gen") }
    .pre = атаке { CASE($a1, "gen") }
    .gender = female
