# machine draft
you-can-only-activate-in-space = Активировать { CASE($a1, "acc") } можно только в космосе.
# machine draft
you = Вы { $a1 ->
         [activate] активируете
        *[deactivate] деактивируете
    } { CASE($a2, "acc") }.
# machine draft
deactivate = деактивировать
# machine draft
activate = активировать
# machine draft
ntsat-mode = // NTSAT-{ $a1 } // Режим: { $a2 ->
        [PRIMARY] ОСНОВНОЙ
       *[STANDBY] ОЖИДАНИЕ
    } //{ $a3 }
