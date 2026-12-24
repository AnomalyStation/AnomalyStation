# machine draft
its-loaded-with = Заряжено: { $a1 } { $a2 }
# BandaStation: code/game/objects/items/credit_holochip.dm
alt-click-to-split = Alt-ЛКМ, чтобы разделить.
# machine draft
merge-into = Объединить
# BandaStation: code/game/objects/items/credit_holochip.dm
extract = Разделить кредиты
# machine draft
holochip = голочип на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .gen = голочипа на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .dat = голочипу на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .acc = голочип на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .ins = голочипом на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .pre = голочипе на { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }
    .gender = male
# BandaStation: code/game/objects/items/credit_holochip.dm
merged = объединено!
# BandaStation: code/game/objects/items/credit_holochip.dm
you-must-be-holding-the-holochip-to = Вы должны держать голочип, чтобы продолжить!
# machine draft
how-many-do-you-want-to-extract = Сколько кредитов вы хотите снять с голочипа? (Макс.: { $a2 } кр.)
# BandaStation: code/game/objects/items/credit_holochip.dm
holochip-2 = Голочип
# machine draft
you-extract-into-a-new-holochip = Вы перекладываете { $a1 } { $a1 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    } в новый голочип.
# BandaStation: code/game/objects/items/credit_holochip.dm
fizzles-and-disappears = { CASE($a1, "acc") } шипит и исчезает!
# machine draft
credit = кр.
