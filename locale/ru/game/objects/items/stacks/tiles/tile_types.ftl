# machine draft
use-while-in-your-hand-to-change = Используйте в руке, чтобы изменить нужный тип { CASE($a1, "gen") }.
# machine draft
superb = великолепно
# machine draft
great = отлично
# BandaStation: code/__DEFINES/food.dm
good = вкусная
# machine draft
fairly-decent = вполне неплохо
# machine draft
mediocre = посредственный
# machine draft
those-could-work-as-a-throwing-weapon = Это может сгодиться как { $a1 ->
        [superb] великолепное
        [great] отличное
        [good] хорошее
        [mediocre] посредственное
       *[other] вполне неплохое
    } метательное оружие.
