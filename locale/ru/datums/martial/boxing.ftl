# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
s-punch-misses = Удар { CASE($a1, "gen") } промахивается по { CASE($a2, "dat") }!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
you-avoid-s-punch = Вы уворачиваетесь от удара { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/cqc.dm
you-hear-a-swoosh = Вы слышите свист!
# BandaStation: code/modules/mob/living/carbon/alien/adult/adult_defense.dm
your-punch-misses = Вы промахиваетесь по { CASE($a1, "dat") }!
# machine draft
youre-by = { $a1 ->
        [uppercutted] { CAPITALIZE(CASE($a2, "nom")) } бьёт вас апперкотом!
        [discombobulated] { CAPITALIZE(CASE($a2, "nom")) } сбивает вас с толку!
       *[other] { CAPITALIZE(CASE($a2, "nom")) } бьёт вас!
    }
# BandaStation: code/datums/elements/high_fiver.dm
you-hear-a-sickening-sound-of-flesh = Вы слышите противный звук удара плоти о плоть!
# machine draft
you = { $a1 ->
        [block] Вы блокируете атаку: { $a2 }!
        [evade] Вы уклоняетесь от атаки: { $a2 }!
        [uppercutted] Вы бьёте { CASE($a2, "acc") } апперкотом!
        [discombobulated] Вы сбиваете { CASE($a2, "acc") } с толку!
       *[other] Вы бьёте { CASE($a2, "acc") }!
    }
# BandaStation: code/datums/martial/boxing.dm
knocks-out-with-a-haymaker = { CAPITALIZE(CASE($a1, "nom")) } вырубает { $a2 } хеймейкером!
# BandaStation: code/datums/martial/boxing.dm
youre-knocked-unconscious-by = Вас вырубает { $a1 }!
# BandaStation: code/datums/martial/boxing.dm
you-knock-out-with-a-haymaker = Вы вырубаете { CASE($a1, "acc") } хеймейкером!
# BandaStation: code/datums/martial/boxing.dm
staggers-with-a-haymaker = { CAPITALIZE(CASE($a1, "nom")) } ошеломляет { CASE($a2, "acc") } хеймейкером!
# BandaStation: code/datums/martial/boxing.dm
youre-nearly-knocked-off-your-feet-by = Вас почти сбивает с ног удар { CASE($a1, "gen") }!
# BandaStation: code/datums/martial/boxing.dm
you-stagger-with-a-haymaker = Вы ошеломляете { CASE($a1, "acc") } хеймейкером!
# machine draft
s = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [evade] уклоняется от атаки
       *[block] блокирует атаку
    }: { $a3 }!
# machine draft
what-moves-you-perform-depend-on-what = <b><i>Какие приёмы вы выполняете, зависит от нажатых кнопок мыши и от того, совпадает ли последняя нажатая кнопка с выбранной рукой при последнем ударе.</i></b>
# machine draft
left-left-right-right-with-the-matching = { CAPITALIZE(CASE($a1, "nom")) }: Левая Левая/Правая Правая соответствующей рукой. Обычный урон.
# machine draft
left-left-right-right-with-the-opposite = { $a1 }: Левой Левой/Правой Правой противоположной рукой. Обычный урон. Если вы слепы, вы нанесёте слепой тычок.
# machine draft
left-right-right-left-with-the-matching = { $a1 }: Левой Правой/Правой Левой соответствующей рукой. Наносит дополнительный урон, но замедляет ваш следующий удар.
# machine draft
left-right-right-left-with-the-opposite = { $a1 }: Левой Правой/Правой Левой противоположной рукой. Выше шанс вырубить цель, но замедляет ваш следующий удар.</b>
# machine draft
while-in-throw-mode-you-can-block = <b><i>В режиме броска вы можете блокировать входящие удары и возвращать немного урона нападающему. Такая блокировка наносит вам немного урона выносливости.</i></b>
# machine draft
you-contemplate-on-the-violence-ahead-vi = <b><i>Вы размышляете о предстоящем насилии, представляя, как лучше нанести удар.</i></b>
# machine draft
left-right-right-left-with-the-opposite-2 = { $a1 }: Левой Правой/Правой Левой противоположной рукой. Выше шанс вырубить цель, но замедляет ваш следующий удар.
# machine draft
any-combination-done-to-a-vulnerable-tar = { $a1 }: Любая комбинация по уязвимой цели становится подлым ударом. Это может вырубить её с одного раза!.</b>
# machine draft
left-right-right-left-with-the-opposite-3 = { $a1 }: Левой Правой/Правой Левой противоположной рукой. Выше шанс нанести критический удар, но замедляет ваш следующий удар.</b>
# machine draft
stringing-together-effective-combos-rest = <b><i>Эффективные комбо восстанавливают часть вашего здоровья и наносят ещё больше урона.</i></b>
# machine draft
your-hunter-boxing-abilities-are-only-ab = <b><i>Ваши способности охотничьего бокса применимы только к разной флоре, фауне и неестественным существам этой вселенной. Против обычных гуманоидов вы просто боксёр.</i></b>
# BandaStation: code/datums/martial/boxing.dm
knocks-the-absolute-bajeezus-out-of-util = { CAPITALIZE(CASE($a1, "nom")) } полностью выбивают всю дурь из { CASE($a2, "gen") } ужасающим { WORD($a3) }{ WORD($a4) }!!!
# BandaStation: code/datums/martial/boxing.dm
you-have-the-absolute-bajeezus-knocked-o = Из вас полностью выбивают всю дурь ударом от { CASE($a1, "gen") }!!!
# BandaStation: code/datums/martial/boxing.dm
you-knock-the-absolute-bajeezus-out-of = Вы полностью выбиваете всю дурь из { CASE($a1, "gen") } своим ужасающим { WORD($a2) }{ WORD($a3) }!!!
# machine draft
you-focus-on-your-form-visualizing-how = <b><i>Вы сосредотачиваетесь на стойке, представляя, как лучше всего нанести удар.</i></b>
# machine draft
your-boxing-abilities-are-only-able-to = <b><i>Ваши боксёрские навыки можно применять только против других боксёров.</i></b>
# machine draft
you-focus-on-your-fists-you-focus = <b><i>Вы сосредотачиваетесь на кулаках. Вы сосредотачиваетесь на приключении. Вы сосредотачиваетесь на охоте.</i></b>
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { WORD($a2) } { CASE($a3, "acc") }!
# machine draft
no-grabbing-while-boxing = захваты в боксе запрещены!
# machine draft
unsportsmanlike-behaviour = неспортивное поведение!
# machine draft
s-punch = удар { CASE($a1, "gen") }
    .gen = удара { CASE($a1, "gen") }
    .dat = удару { CASE($a1, "gen") }
    .acc = удар { CASE($a1, "gen") }
    .ins = ударом { CASE($a1, "gen") }
    .pre = ударе { CASE($a1, "gen") }
    .gender = male
# machine draft
straight-punch = Прямой удар
# machine draft
left-right-hook = Левый/правый хук
# machine draft
sucker-punch = Удар исподтишка
