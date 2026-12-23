# machine draft
the-tie-can-be-tied-with-alt = Галстук можно завязать Alt-кликом.
# machine draft
the-tie-can-be-untied-with-alt = Галстук можно развязать Alt-кликом.
# machine draft
you-concentrate-as-you-begin = Вы сосредоточенно начинаете { $a1 ->
        [untying] развязывать
       *[tying] завязывать
    } { CASE($a2, "acc") }...
# machine draft
untying = развязывание
# machine draft
tying = связывание
# machine draft
your-fingers-fumble-away-from-as-your = Ваши пальцы соскальзывают с { CASE($a1, "gen") }, когда ваша концентрация нарушается.
# machine draft
you-just-cant-seem-to-get-a = Вам никак не удаётся нормально ухватить { CASE($a1, "acc") }!
# machine draft
adjusts-tie = { CAPITALIZE(CASE($a1, "nom")) } поправляет галстук{ $a3 }.
# machine draft
and-runs-a-hand-across-head = {" "}и проводит рукой по своей голове
# machine draft
you-successfully = Вы успешно { $a1 ->
        [tied] завязали
       *[untied] развязали
    } { CASE($a2, "acc") }!
# machine draft
tied = связано
# machine draft
untied = развязан
# machine draft
wearing-suits = { $a1 ->
        [below] носится под костюмом
       *[above] носится поверх костюма
    }
# BandaStation: code/modules/mob/living/living.dm
below = под
# BandaStation: code/modules/mob/living/living.dm
above = над
# machine draft
wear-suit = { $a1 ->
        [below] Носить под костюмом
       *[above] Носить поверх костюма
    }
# machine draft
untie = Развязать
# machine draft
tie = Ничья
# machine draft
puts-to-chest-it-looks-like-wont = { CAPITALIZE(CASE($a1, "nom")) } прижимает { CASE($a2, "acc") } к своей груди! Похоже, { WORD($a4) } мало что { GENDER($a4) ->
        [plural] услышат
       *[other] услышит
    }!
# machine draft
places-against-s-and-listens-attentively = { CAPITALIZE(CASE($a1, "nom")) } прикладывает { CASE($a2, "acc") } к { CASE($a4, "dat") } { CASE($a3, "gen") } и внимательно слушает.
# machine draft
you-place-against-s-fat-load-of = Вы прикладываете { CASE($a1, "acc") } к { CASE($a3, "dat") } { CASE($a2, "gen") }. Толку от этого мало, ведь вы не слышите.
# machine draft
you-place-against-s = Вы прикладываете { CASE($a1, "acc") } к { CASE($a3, "dat") } { CASE($a2, "gen") }:{"\u000A"}
# machine draft
not-breathing = <span class='danger ml-1'>{ WORD($a1) } не { GENDER($a1) ->
        [plural] дышат
       *[other] дышит
    }!</span>{"\u000A"}
# machine draft
you-hear-fluid-in-lungs = <span class='danger ml-1'>Вы слышите жидкость в { WORD($a1) } лёгких!</span>{"\u000A"}
# machine draft
breathing-heavily = <span class='danger ml-1'>{ WORD($a1) } тяжело { GENDER($a1) ->
        [plural] дышат
       *[other] дышит
    }!</span>{"\u000A"}
# machine draft
breathing-normally = <span class='notice ml-1'>{ WORD($a1) } нормально { GENDER($a1) ->
        [plural] дышат
       *[other] дышит
    }.</span>{"\u000A"}
# machine draft
you-dont-hear-a-heartbeat = <span class='danger ml-1'>Вы не слышите сердцебиения!</span>{"\u000A"}
# machine draft
you-hear-a-weak-heartbeat = <span class='danger ml-1'>Вы слышите слабое сердцебиение.</span>{"\u000A"}
# machine draft
you-hear-a-healthy-heartbeat = <span class='notice ml-1'>Вы слышите здоровое сердцебиение.</span>{"\u000A"}
# machine draft
you-carefully-press-down-on-s-abdomen = Вы осторожно надавливаете на живот { CASE($a1, "gen") }:{"\u000A"}
# machine draft
presses-their-hands-against-s-abdomen = { CAPITALIZE(CASE($a1, "nom")) } прижимает ладони к животу { CASE($a2, "gen") }.
# machine draft
liver-feels-firm = <span class='danger ml-1'>{ WORD($a1) } печень твёрдая на ощупь.</span>{"\u000A"}
# machine draft
screams-when-you-lift-your-hand-from = <span class='danger ml-1'>{ CAPITALIZE(CASE($a1, "nom")) } кричит, когда вы убираете руку с { GENDER($a2) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } аппендикса!</span>{"\u000A"}
# machine draft
you-dont-find-anything-abnormal = <span class='notice ml-1'>Вы не находите ничего необычного.</span>{"\u000A"}
# machine draft
cant-do-that = так нельзя!
# machine draft
you-carefully-press-your-fingers-to-s = Вы осторожно прижимаете пальцы к шее { CASE($a1, "gen") }:{"\u000A"}
# machine draft
presses-their-fingers-against-s-neck = { CAPITALIZE(CASE($a1, "nom")) } прижимает пальцы к шее { CASE($a2, "gen") }.
# machine draft
you-carefully-press-your-fingers-to-s-2 = Вы осторожно прижимаете пальцы к { CASE($a2, "dat") } { CASE($a1, "gen") }:{"\u000A"}
# machine draft
presses-their-fingers-against-s = { CAPITALIZE(CASE($a1, "nom")) } прижимает пальцы к { CASE($a3, "dat") } { CASE($a2, "gen") }.
# machine draft
you-cant-find-a-pulse = <span class='danger ml-1'>Вы не можете нащупать пульс!</span>{"\u000A"}
# machine draft
irregular = неровный
# machine draft
weak = слабый
# machine draft
regular = обычный
# machine draft
thready = нитевидный
# machine draft
strong = сильный
# machine draft
pulse-is-and = <span class='notice ml-1'>{ WORD($a1) } пульс { $a2 } и { $a3 }.</span>{"\u000A"}
# machine draft
has-been-set-to-mode = { CAPITALIZE(CASE($a1, "nom")) } переключён{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    } в режим { CASE($a2, "gen") }.
# machine draft
sell = 'Продать'
# machine draft
get-price = 'Узнать цену'
# machine draft
value = { $a1 ->
        [Sold] Продано
       *[other] Оценка
    }: { $a2 }, стоимость: <b>{ $a3 }</b> { $a3 ->
        [one] кредит
        [few] кредита
        [many] кредитов
       *[other] кредита
    }{ $a5 }.{ $a6 }
# machine draft
sold = Продано
# machine draft
getting-the-price-of = Узнаём цену
# machine draft
exportable-contents-included = {" "}(включая экспортируемое содержимое)
# machine draft
taken-as-processing-fee = <b>{ $a1 }</b> { $a1 ->
        [one] кредит удержан
        [few] кредита удержано
       *[many] кредитов удержано
    } в качестве комиссии за обработку.
# machine draft
there-is-no-export-value-for-or = Нет экспортной стоимости у { CASE($a1, "gen") } или любых предметов внутри.
# machine draft
the-tie-can-be-worn-above-or = Галстук можно носить поверх костюма или под ним. Alt+ПКМ для переключения.
# machine draft
looking-closely-you-can-see-that-its = Присмотревшись, вы видите, что на самом деле это искусно замаскированный галстук на зажиме.
# machine draft
you-hear-a-rapid-irregular-heartbeat = <span class='danger ml-1'>Вы слышите частое, неровное сердцебиение.</span>{"\u000A"}
# machine draft
you-cant-feel-anything-where-liver-would = <span class='danger ml-1'>Вы ничего не нащупываете там, где должна быть печень.</span>{"\u000A"}
# machine draft
you-cant-feel-anything-where-appendix-wo = <span class='danger ml-1'>Вы ничего не нащупываете там, где должен быть аппендикс.</span>{"\u000A"}
# machine draft
text = { CASE($a1, "nom") } - { $a2 }
    .gen = { CASE($a1, "gen") } - { $a2 }
    .dat = { CASE($a1, "dat") } - { $a2 }
    .acc = { CASE($a1, "acc") } - { $a2 }
    .ins = { CASE($a1, "ins") } - { $a2 }
    .pre = { CASE($a1, "pre") } - { $a2 }
    .gender = { GENDER($a1) }
# machine draft
would-you-like-to-change-the-name = Хотите изменить имя на бирке?
# machine draft
pet-naming = Имя питомца
