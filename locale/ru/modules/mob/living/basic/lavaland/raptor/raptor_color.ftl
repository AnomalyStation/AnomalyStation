# machine draft
your-tall-stature-will-crush-were-you = Ваш высокий рост раздавит { CASE($a1, "acc") }, если вы попытаетесь ехать на { CASE($a2, "pre") }!
# machine draft
the-atmosphere-is-too-thin-for-you = Атмосфера слишком разрежена, чтобы вы могли лететь!
# machine draft
you-begin-gently-hovering-above-ground-a = Вы начинаете мягко парить над землёй, пока { CASE($a1, "nom") } на вашей спине яростно машет крыльями{ $a3 }!
# machine draft
struggling-to-keep-you-up-in-the = , изо всех сил удерживая вас в воздухе
# machine draft
you-settle-gently-back-onto-the-ground = Вы мягко опускаетесь на землю{ $a1 }...
# machine draft
on-your-back-breathing-out-a-sigh = , { CAPITALIZE(CASE($a1, "nom")) } на вашей спине выдыхает с облегчением
# machine draft
text = { $a1 ->
        [red] красный
        [purple] фиолетовый
        [green] зелёный
        [white] белый
        [yellow] жёлтый
        [black] чёрный
        [blue] синий
       *[other] { $a1 }
    } { $a2 }
    .gen = { $a1 ->
        [red] красного
        [purple] фиолетового
        [green] зелёного
        [white] белого
        [yellow] жёлтого
        [black] чёрного
        [blue] синего
       *[other] { $a1 }
    } { CASE($a2, "gen") }
    .dat = { $a1 ->
        [red] красному
        [purple] фиолетовому
        [green] зелёному
        [white] белому
        [yellow] жёлтому
        [black] чёрному
        [blue] синему
       *[other] { $a1 }
    } { CASE($a2, "dat") }
    .acc = { $a1 ->
        [red] красного
        [purple] фиолетового
        [green] зелёного
        [white] белого
        [yellow] жёлтого
        [black] чёрного
        [blue] синего
       *[other] { $a1 }
    } { CASE($a2, "acc") }
    .ins = { $a1 ->
        [red] красным
        [purple] фиолетовым
        [green] зелёным
        [white] белым
        [yellow] жёлтым
        [black] чёрным
        [blue] синим
       *[other] { $a1 }
    } { CASE($a2, "ins") }
    .pre = { $a1 ->
        [red] красном
        [purple] фиолетовом
        [green] зелёном
        [white] белом
        [yellow] жёлтом
        [black] чёрном
        [blue] синем
       *[other] { $a1 }
    } { CASE($a2, "pre") }
    .gender = male
