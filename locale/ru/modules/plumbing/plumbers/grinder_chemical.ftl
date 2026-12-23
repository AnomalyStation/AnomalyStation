# machine draft
use-empty-hand-to-change-operation-mode = Используйте пустую руку, чтобы сменить режим работы. Сейчас: { $a1 ->
        [Grinding] измельчение
       *[Juicing] выжимка сока
    }
# machine draft
anchor-first-to-start = Сначала закрепите, чтобы начать { $a1 ->
        [grind] измельчение
       *[juice] выжимку сока
    }.
# machine draft
you-dump-items-from-into-the-grinder = Вы высыпаете предметы из { CASE($a1, "gen") } в измельчитель.
# machine draft
anchor-first-to-star = Сначала закрепите, чтобы начать { $a1 ->
        [grind] измельчение
       *[juice] выжимку сока
    }.
# machine draft
you-attempt-to = Вы пытаетесь { $a1 ->
        [grind] измельчить { CASE($a2, "acc") }
       *[juice] выжать сок из { CASE($a2, "gen") }
    }.
