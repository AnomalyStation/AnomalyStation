# machine draft
you-wrestle-with-but-it-wont-fold = Вы боретесь с { CASE($a1, "ins") }, но он не сложится, пока расстёгнут.
# machine draft
there-are-too-many-things-inside-of = Внутри { CASE($a1, "gen") } слишком много вещей, чтобы сложить { CASE($a1, "acc") }!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
folds-up = { CAPITALIZE($a1) } сворачивает { CASE($a2, "acc") }.
# machine draft
remove = { $a1 ->
         [Paper] Снять бумагу
        *[Tag] Снять бирку
    }
# machine draft
the-tag-reads = На бирке написано: { $a1 }
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
theres-a-paper-pinned-to-the-bag = К мешку приколот листок бумаги, но вы не можете разобрать, что на нём написано.
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
the-walls-of-the-bag-are-thin = Стенки мешка достаточно тонкие, чтобы сканировать через них с помощью <b>анализатора здоровья</b>.
# machine draft
you-cut-the-tag-off = Вы срезаете бирку с { CASE($a1, "gen") }.
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
paper-removed = бумага убрана
# machine draft
you-cant-fold-while-youre-inside-of = Вы не можете сложить { CASE($a1, "acc") }, пока находитесь внутри!
# machine draft
you-cant-recursively-fold-bluespace-body = Вы не можете рекурсивно сложить блюспейс-мешки для трупов!
# machine draft
youre-suddenly-forced-into-a-tiny-compre = Вас внезапно вталкивает в крошечное сжатое пространство!
# machine draft
you-hear-a-faint-hiss-and-a = Вы слышите слабое шипение, и белая дымка заполняет ваше зрение...
# machine draft
you-wrestle-with-but-it-wont-fold-2 = Вы борётесь с { CASE($a1, "ins") }, но он не складывается, пока застёгнуты ремни.
# machine draft
the-buckles-on-are-cinched-down-preventi = Пряжки на { CASE($a1, "pre") } затянуты, не давая ему открыться.
# machine draft
someone-in-begins-to-wriggle = Кто-то в { CASE($a1, "pre") } начинает извиваться!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-hear-straining-cloth-from = Вы слышите, как трещит ткань внутри { CASE($a1, "gen") }.
# machine draft
successfully-broke-out-of = { CAPITALIZE(CASE($a1, "nom")) } успешно вырывается из { CASE($a2, "gen") }!
# machine draft
you-successfully-break-out-of = Вы успешно вырываетесь из { CASE($a1, "gen") }!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-fail-to-break-out-of = Вы не смогли выбраться из { CASE($a1, "gen") }!
# machine draft
you-cant-close-the-buckles-while-is = Вы не можете застегнуть пряжки, пока { CAPITALIZE(CASE($a1, "nom")) } расстёгнут{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
you-cant-reach-the-buckles-from-here = Вы не можете дотянуться до ремней отсюда!
# machine draft
begins-cinching-down-the-buckles-on = { CAPITALIZE(CASE($a1, "nom")) } начинает затягивать пряжки на { CASE($a2, "pre") }.
# machine draft
cinches = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [un] расстёгивает
        *[other] затягивает
    } { CASE($a3, "acc") }.
# machine draft
you-cinch = Вы { $a1 ->
         [un] расстёгиваете
        *[other] затягиваете
    } { CASE($a2, "acc") }.
# machine draft
you-hear-stretching-followed-by-metal-cl = Вы слышите растяжение, за которым следует металлический щелчок из { CASE($a1, "gen") }.
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
it-looks-worn = Выглядит изношенным.
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
it-appears-moderately-worn = Выглядит изрядно изношенным.
# BandaStation: code/game/machinery/_machinery.dm
its-falling-apart = Разваливается на части!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-feel-a-cold-numbing-sensation = Вы чувствуете холод и онемение...
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-can-feel-your-fingers-and-toes = Вы снова чувствуете пальцы рук и ног.
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
something-in-begins-to-wriggle = Что-то внутри { CASE($a1, "gen") } начинает шевелиться!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-start-wriggling-attempting-to-climb = Вы начинаете извиваться, пытаясь выбраться из { CASE($a1, "gen") }... (Это займёт около { $a2 }).
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
climbs-out-of = { CAPITALIZE(CASE($a1, "nom")) } выбирается из { CASE($a2, "gen") }!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
you-successfully-climb-out-of = Вы успешно выбрались из { CASE($a1, "gen") }!
# BandaStation: code/game/objects/structures/crates_lockers/closets/bodybag.dm
unwinds-into-threads = { CAPITALIZE(CASE($a1, "nom")) } распадается на куски!
# machine draft
you-start-wriggling-attempting-to-loosen = Вы начинаете ёрзать, пытаясь ослабить пряжки { CASE($a1, "gen") }... (это займёт около { $a2 }.)
# machine draft
you-feel-the-lining-of-tighten-around = Вы чувствуете, как подкладка { CASE($a1, "gen") } стягивается вокруг вас! Скоро выбраться не получится!
# machine draft
fold-up = Сложить
# machine draft
pin-paper = Прикрепить бумагу
# machine draft
scan-contents = Просканировать содержимое
