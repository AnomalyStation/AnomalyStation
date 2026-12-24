# BandaStation: code/modules/projectiles/ammunition/_ammunition.dm
our-legal-team-has-determined-the-offens = Наша юридическая команда определила, что оружейная способность { $a1 } патронов является эзотерическим.
# machine draft
most-monkeys-our-legal-team-subjected-to = Большинство обезьян, подвергнутых нашей юридической командой этим { $a1 } патронам, умерли от ран после { $a2 } в упор, получая { $a3 } за патрон.
# machine draft
collapsed-from-exhaustion-after-of-these = { CAPITALIZE($a1) } падали от изнеможения после { $a2 } патронами калибра { $a3 }.
# BandaStation: code/modules/projectiles/ammunition/_ammunition.dm
you-fail-to-collect-anything = Вам не удаётся ничего собрать!
# machine draft
you-collect-now-contains = Вы собираете { $a1 } { $a1 ->
        [one] патрон
        [few] патрона
       *[many] патронов
    }. Теперь в { CASE($a3, "pre") } { $a4 } { $a4 ->
        [one] патрон
        [few] патрона
       *[many] патронов
    }.
# machine draft
shot = выстрелов: { $a1 }
# machine draft
most-monkeys = Большинство обезьян
# machine draft
more-fortunate-monkeys = Более везучие обезьяны
# machine draft
impact = { $a1 } { $a1 ->
        [one] попадания
       *[other] попаданий
    }
# machine draft
this-one-is-spent = {" "}Выстрел уже произведён.
# machine draft
text = { WORD($a1) }{ WORD($a2) }
