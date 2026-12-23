# machine draft
text = { $a2 } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .gen = { CASE($a2, "gen") } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .dat = { CASE($a2, "dat") } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .acc = { CASE($a2, "acc") } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .ins = { CASE($a2, "ins") } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .pre = { CASE($a2, "pre") } { $a1 ->
        [cargo] отдела снабжения
        [command] командования
        [engineering] инженерного отдела
        [medical] медицинского отдела
        [science] научного отдела
        [security] службы безопасности
        [service] отдела обслуживания
       *[other] ({ $a1 })
    }
    .gender = { GENDER($a2) }
