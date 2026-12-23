# BandaStation: code/game/machinery/computer/accounting.dm
paycheck-advance = Выплата аванса
# machine draft
raised = поднято
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
cut = разрезаете
# machine draft
paycheck-to = Зарплата { $a1 ->
         [raised] повышена
        *[cut] урезана
    } до { $a2 }{ $a3 }.
# machine draft
paycheck = Зарплата { $a1 ->
         [raised] повышена
        *[cut] урезана
    }
